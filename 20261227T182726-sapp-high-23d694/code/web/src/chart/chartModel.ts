import type { Berth, BoardResponse, CallResponse, ClosureResponse } from '../api/schema';
import type { Period } from '../board/period';
import { dayMs, hourMs, minuteMs } from '../time/time';
import { assignLanes, labelRem } from './labels';
import { chartRem, overlaps, toPercent } from './scale';
import { neededTide, nextHighWater, passageWindows, readTides, rulesAt, tideHeight, type TideMark } from './tide';

/** A stay to draw, planned or only proposed. */
export interface ChartStay {
  call: CallResponse;
  berth: string;
  arrival: number;
  isProposed: boolean;
}

export interface ChartBar extends ChartStay {
  left: number;
  width: number;
  /** The parts of the bar in which the ship moves, in percent of the bar. */
  inbound: number;
  outbound: number;
  startsEarlier: boolean;
  endsLater: boolean;
  lane: number;
  labelRem: number;
}

export interface ChartRow {
  berth: Berth;
  bars: ChartBar[];
  laneCount: number;
  tones: Tone[];
}

/** How deep the water at a berth is at one place of the time axis, from 0 for the shallowest on the board to 1. */
export interface Tone {
  left: number;
  depth: number;
}

export interface ChartSpan {
  left: number;
  width: number;
}

export interface TideModel {
  curve: { left: number; bottom: number }[];
  marks: (TideMark & { left: number })[];
  nextHigh: TideMark | undefined;
}

export interface PassageModel {
  vessel: string;
  windows: ChartSpan[];
  /** Where the tide must reach, unless new rules change that within the period. */
  neededBottom: number | undefined;
}

export interface ChartModel {
  hours: (ChartSpan & { isDark: boolean })[];
  ticks: { at: number; left: number; isMidnight: boolean; hasLabel: boolean }[];
  closures: (ChartSpan & { closure: ClosureResponse })[];
  tide: TideModel;
  passage: PassageModel | undefined;
  rows: ChartRow[];
  hasStays: boolean;
}

const tideSteps = 192;
const toneSteps = 96;
const tickHours = 6;
const tickLabelRem = 4;
const tideMarkRem = 7;

export function plannedStays(calls: readonly CallResponse[]): ChartStay[] {
  return calls.flatMap((call) =>
    call.status === 'Planned' && call.plannedBerth !== null && call.plannedArrival !== null
      ? [{ call, berth: call.plannedBerth, arrival: Date.parse(call.plannedArrival), isProposed: false }]
      : [],
  );
}

export function buildChart(board: BoardResponse, period: Period, stays: readonly ChartStay[], chosen: CallResponse | undefined): ChartModel {
  const tides = readTides(board.tides);
  const range = tideRange(tides);
  const rows = buildRows(board, period, stays, tides);
  return {
    hours: buildHours(period),
    ticks: buildTicks(period),
    closures: board.closures.flatMap((closure) => {
      const closed = { from: Date.parse(closure.from), to: Date.parse(closure.to) };
      return overlaps(closed, period) ? [{ closure, ...toSpan(closed, period) }] : [];
    }),
    tide: buildTide(tides, range, period),
    passage: chosen && buildPassage(board, tides, range, period, chosen),
    rows,
    hasStays: rows.some((row) => row.bars.length > 0),
  };
}

function toSpan(part: Period, period: Period): ChartSpan {
  const left = toPercent(part.from, period);
  return { left, width: toPercent(part.to, period) - left };
}

function buildHours(period: Period): ChartModel['hours'] {
  const first = Math.floor(period.from / hourMs);
  const count = Math.ceil(period.to / hourMs) - first;
  return Array.from({ length: count }, (_, index) => {
    const hour = first + index;
    return { ...toSpan({ from: hour * hourMs, to: (hour + 1) * hourMs }, period), isDark: hour % 2 === 0 };
  });
}

function buildTicks(period: Period): ChartModel['ticks'] {
  const step = tickHours * hourMs;
  const first = Math.ceil(period.from / step);
  const count = Math.ceil(period.to / step) - first;
  return Array.from({ length: count }, (_, index) => {
    const at = (first + index) * step;
    const left = toPercent(at, period);
    return { at, left, isMidnight: at % dayMs === 0, hasLabel: ((100 - left) / 100) * chartRem >= tickLabelRem };
  });
}

interface Range {
  low: number;
  high: number;
}

function tideRange(tides: readonly TideMark[]): Range {
  const heights = tides.map((tide) => tide.height);
  return { low: Math.min(0, ...heights), high: Math.max(1, ...heights) * 1.1 };
}

function toBottom(height: number, range: Range): number {
  return Math.min(Math.max(((height - range.low) / (range.high - range.low)) * 100, 0), 100);
}

function sample<T>(period: Period, steps: number, tides: readonly TideMark[], read: (height: number, left: number) => T): T[] {
  return Array.from({ length: steps + 1 }, (_, index) => index / steps).flatMap((share) => {
    const height = tideHeight(tides, period.from + share * (period.to - period.from));
    return height === undefined ? [] : [read(height, share * 100)];
  });
}

function buildTide(tides: readonly TideMark[], range: Range, period: Period): TideModel {
  const marks: TideModel['marks'] = [];
  for (const tide of tides) {
    const left = Math.min(Math.max(toPercent(tide.at, period) - (tideMarkRem / chartRem) * 50, 0), 100 - (tideMarkRem / chartRem) * 100);
    const previous = marks.at(-1);
    const isClear = previous === undefined || ((left - previous.left) / 100) * chartRem >= tideMarkRem;
    if (tide.at >= period.from && tide.at <= period.to && isClear) {
      marks.push({ ...tide, left });
    }
  }
  return {
    curve: sample(period, tideSteps, tides, (height, left) => ({ left, bottom: toBottom(height, range) })),
    marks,
    nextHigh: nextHighWater(tides, period.from),
  };
}

function buildPassage(board: BoardResponse, tides: readonly TideMark[], range: Range, period: Period, call: CallResponse): PassageModel {
  const [needed, neededAtEnd] = [period.from, period.to].map((at) => {
    const rules = rulesAt(board.rules, at);
    return rules && neededTide(rules, call.draught);
  });
  return {
    vessel: call.vesselName,
    windows: passageWindows(tides, board.rules, call.draught, period).map((window) => toSpan(window, period)),
    neededBottom: needed === undefined || needed !== neededAtEnd ? undefined : toBottom(needed, range),
  };
}

function buildRows(board: BoardResponse, period: Period, stays: readonly ChartStay[], tides: readonly TideMark[]): ChartRow[] {
  const heights = tides.map((tide) => tide.height);
  const depths = board.berths.map((berth) => berth.depth);
  const shallowest = Math.min(...depths) + Math.min(...heights);
  const deepest = Math.max(...depths) + Math.max(...heights);
  return board.berths.map((berth) => {
    const bars = stays.filter((stay) => stay.berth === berth.code).flatMap((stay) => buildBar(board, period, stay));
    const lanes = assignLanes(bars.map((bar) => ({ left: bar.left, width: bar.width, label: bar.call.vesselName })));
    return {
      berth,
      bars: bars.map((bar, index) => ({ ...bar, lane: lanes[index] ?? 0 })),
      laneCount: Math.max(1, ...lanes.map((lane) => lane + 1)),
      tones: sample(period, toneSteps, tides, (height, left) => ({ left, depth: (berth.depth + height - shallowest) / (deepest - shallowest) })),
    };
  });
}

function buildBar(board: BoardResponse, period: Period, stay: ChartStay): Omit<ChartBar, 'lane'>[] {
  const transit = (rulesAt(board.rules, stay.arrival)?.transitMinutes ?? 0) * minuteMs;
  const departure = stay.arrival + stay.call.stayMinutes * minuteMs;
  const visit = { from: stay.arrival - transit, to: departure + transit };
  if (!overlaps(visit, period)) {
    return [];
  }
  const span = toSpan(visit, period);
  const toShare = (part: Period) => (toSpan(part, period).width / span.width) * 100;
  return [
    {
      ...stay,
      ...span,
      inbound: toShare({ from: visit.from, to: stay.arrival }),
      outbound: toShare({ from: departure, to: visit.to }),
      startsEarlier: visit.from < period.from,
      endsLater: visit.to > period.to,
      labelRem: labelRem(stay.call.vesselName),
    },
  ];
}
