import type { Berth, BoardResponse, RulesResponse } from '../api/schema';
import { DAY, HOUR, MINUTE, type Period } from '../shared/time';
import { clip, type Extent, extentIn, packLanes, withLabel } from './lanes';
import { nextHighWater, sampleTide, type TideMark, tideMarks } from './tide';

const TICK_EVERY = 6 * HOUR;
const TONE_EVERY = HOUR;

/** The drawing shows at least this many metres, so that a quiet tide looks quiet. */
const LEAST_TOP = 6;
const ROOM_ABOVE_HIGH_WATER = 1.35;

/** Texts at the right end of the chart need this much time to fit. */
const TICK_SPAN = 2.5 * HOUR;

/** A ship at a berth, planned or only proposed. */
export interface Stay {
  callId: string;
  vessel: string;
  berth: string;
  arrival: number;
  stayMinutes: number;
  isProposed: boolean;
}

export interface StayBar extends Stay {
  span: Period;
  box: Extent;
  /** Whether the text belongs at the right side of the box. */
  endsWithView: boolean;
  /** The parts in view, within the box. */
  inbound: Extent | undefined;
  alongside: Extent | undefined;
  outbound: Extent | undefined;
}

export interface ClosureBar {
  id: string;
  reason: string;
  band: Extent;
  span: Period;
  box: Extent;
  endsWithView: boolean;
}

export interface TideModel {
  /** The heights at the edges of the drawing, with room for a text above the highest water. */
  bottom: number;
  top: number;
  curve: { x: number; height: number }[];
  marks: (TideMark & { x: number })[];
  /** How deep the water is over time, from 0 at the lowest known tide to 1 at the highest. */
  tones: { x: number; depth: number }[];
  next: TideMark | undefined;
}

export interface ChartModel {
  ticks: { x: number; at: number; startsDay: boolean }[];
  tide: TideModel;
  closureLanes: ClosureBar[][];
  passable: Extent[];
  berths: { berth: Berth; lanes: StayBar[][] }[];
}

export interface ChartInput {
  board: BoardResponse;
  period: Period;
  proposed: Stay[];
  passable: Period[];
  now: number;
}

export function describeChart({ board, period, proposed, passable, now }: ChartInput): ChartModel {
  const bars = [...plannedStays(board), ...proposed].flatMap((stay) => stayBar(stay, board.rules, period) ?? []);
  return {
    ticks: ticksIn(period),
    tide: describeTide(board, period, now),
    closureLanes: packLanes(board.closures.flatMap((closure) => closureBar(closure, period) ?? [])),
    passable: passable.map((window) => extentIn(window, period)),
    berths: board.berths.map((berth) => ({ berth, lanes: packLanes(bars.filter((bar) => bar.berth === berth.code)) })),
  };
}

function plannedStays(board: BoardResponse): Stay[] {
  return board.calls.flatMap((call) =>
    call.status === 'Planned' && call.plannedBerth !== null && call.plannedArrival !== null
      ? {
          callId: call.id,
          vessel: call.vesselName,
          berth: call.plannedBerth,
          arrival: Date.parse(call.plannedArrival),
          stayMinutes: call.stayMinutes,
          isProposed: false,
        }
      : [],
  );
}

function stayBar(stay: Stay, rules: RulesResponse[], period: Period): StayBar | undefined {
  const inForce = rules.findLast((version) => Date.parse(version.validFrom) <= stay.arrival) ?? rules[0];
  const transit = (inForce?.transitMinutes ?? 0) * MINUTE;
  const departure = stay.arrival + stay.stayMinutes * MINUTE;
  const visible = clip({ from: stay.arrival - transit, to: departure + transit }, period);
  if (!visible) {
    return undefined;
  }
  const { span, box, endsWithView } = place(visible, period);
  const partOf = (from: number, to: number) => {
    const part = clip({ from, to }, period);
    return part && extentIn(part, span);
  };
  return {
    ...stay,
    span,
    box,
    endsWithView,
    inbound: partOf(stay.arrival - transit, stay.arrival),
    alongside: partOf(stay.arrival, departure),
    outbound: partOf(departure, departure + transit),
  };
}

function closureBar(closure: BoardResponse['closures'][number], period: Period): ClosureBar | undefined {
  const visible = clip({ from: Date.parse(closure.from), to: Date.parse(closure.to) }, period);
  return visible && { id: closure.id, reason: closure.reason, band: extentIn(visible, period), ...place(visible, period) };
}

function place(visible: Period, period: Period) {
  const span = withLabel(visible, period);
  return { span, box: extentIn(span, period), endsWithView: span.from < visible.from };
}

function ticksIn(period: Period) {
  const ticks: ChartModel['ticks'] = [];
  for (let at = Math.ceil(period.from / TICK_EVERY) * TICK_EVERY; at <= period.to - TICK_SPAN; at += TICK_EVERY) {
    ticks.push({ at, x: positionOf(at, period), startsDay: at % DAY === 0 });
  }
  return ticks;
}

function describeTide(board: BoardResponse, period: Period, now: number): TideModel {
  const heights = board.tides.map((point) => point.height);
  const [lowest, highest] = [Math.min(...heights), Math.max(...heights)];
  const range = highest - lowest || 1;
  const reference = now >= period.from && now < period.to ? now : period.from;
  return {
    bottom: Math.min(0, lowest),
    top: Math.max(LEAST_TOP, highest * ROOM_ABOVE_HIGH_WATER),
    curve: sampleTide(board.tides, period).map(({ at, height }) => ({ x: positionOf(at, period), height })),
    marks: tideMarks(board.tides)
      .filter((mark) => mark.at >= period.from && mark.at < period.to)
      .map((mark) => ({ ...mark, x: positionOf(mark.at, period) })),
    tones: sampleTide(board.tides, period, TONE_EVERY).map(({ at, height }) => ({
      x: positionOf(at, period),
      depth: (height - lowest) / range,
    })),
    next: nextHighWater(board.tides, reference),
  };
}

const positionOf = (at: number, period: Period) => (100 * (at - period.from)) / (period.to - period.from);
