import type { BoardResponse, CallResponse } from '../api/schema';
import { minutes, overlaps, periodHours, type Span } from '../shared/time';
import { lineHeight, measureName } from './text';
import { rulesAt } from './tide';

/** The narrowest the time axis gets, in rem. A wider chart only adds room between the ships. */
export const chartWidth = periodHours;

const shipHeight = 1.5;
const laneGap = 0.5;
const besideGap = 0.375;
const lowestRow = 6.5;

export interface Stay {
  callId: string;
  vessel: string;
  berth: string;
  arrival: number;
  stayMinutes: number;
  isPlanned: boolean;
}

/** A part of the time axis, in percent of its width. */
export interface Extent {
  left: number;
  width: number;
}

export interface ShipBar extends Stay {
  stay: Extent;
  transits: Extent[];
  startsBefore: boolean;
  endsAfter: boolean;
  /** The name runs from the start of the stay to the right, or from its end to the left where the chart ends. */
  namedFrom: 'start' | 'end';
  nameWidth: number;
  top: number;
}

export interface BerthRow {
  berth: BoardResponse['berths'][number];
  height: number;
  bars: ShipBar[];
}

interface Lane {
  right: number;
  lines: number;
}

export function extentOf(span: Span, period: Span): Extent {
  const length = period.to - period.from;
  const left = Math.min(Math.max(span.from, period.from), period.to);
  const right = Math.min(Math.max(span.to, period.from), period.to);
  return { left: ((left - period.from) / length) * 100, width: ((right - left) / length) * 100 };
}

export function plannedStay(call: CallResponse): Stay[] {
  if (call.status !== 'Planned' || call.plannedBerth === null || call.plannedArrival === null) {
    return [];
  }
  return [stayOf(call, call.plannedBerth, call.plannedArrival, true)];
}

export function stayOf(call: CallResponse, berth: string, arrival: string, isPlanned: boolean): Stay {
  return { callId: call.id, vessel: call.vesselName, berth, arrival: Date.parse(arrival), stayMinutes: call.stayMinutes, isPlanned };
}

export function layOutBerths(board: BoardResponse, stays: readonly Stay[], period: Span): BerthRow[] {
  return board.berths.map((berth) => {
    const visits = stays
      .filter((stay) => stay.berth === berth.code)
      .map((stay) => ({ stay, parts: visitParts(stay, board) }))
      .filter(({ parts }) => overlaps({ from: parts.entry.from, to: parts.exit.to }, period))
      .sort((first, second) => first.stay.arrival - second.stay.arrival);
    return { berth, ...stack(visits, period) };
  });
}

function visitParts(stay: Stay, board: BoardResponse) {
  const transit = minutes(rulesAt(board.rules, stay.arrival)?.transitMinutes ?? 0);
  const departure = stay.arrival + minutes(stay.stayMinutes);
  return {
    entry: { from: stay.arrival - transit, to: stay.arrival },
    stay: { from: stay.arrival, to: departure },
    exit: { from: departure, to: departure + transit },
  };
}

/** Puts ships next to each other as long as neither the bars nor the names touch, and below each other when they would. */
function stack(visits: { stay: Stay; parts: ReturnType<typeof visitParts> }[], period: Span) {
  const lanes: Lane[] = [];
  const placed = visits.map(({ stay, parts }) => {
    const name = measureName(stay.vessel);
    const extent = extentOf(parts.stay, period);
    const visit = extentOf({ from: parts.entry.from, to: parts.exit.to }, period);
    const start = toRem(extent.left);
    const fits = start + name.width <= chartWidth;
    const nameStart = fits ? start : toRem(extent.left + extent.width) - name.width;
    const left = Math.min(toRem(visit.left), nameStart);
    const right = Math.max(toRem(visit.left + visit.width), nameStart + name.width);
    const lane = takeLane(lanes, left, right, name.lines);
    const bar = {
      ...stay,
      stay: extent,
      transits: [parts.entry, parts.exit].map((transit) => extentOf(transit, period)).filter((transit) => transit.width > 0),
      startsBefore: parts.stay.from < period.from,
      endsAfter: parts.stay.to > period.to,
      namedFrom: fits ? ('start' as const) : ('end' as const),
      nameWidth: name.width,
    };
    return { bar, lane };
  });
  const tops = lanes.map((_, index) => laneGap + lanes.slice(0, index).reduce((sum, lane) => sum + heightOf(lane), 0));
  return {
    height: Math.max(lowestRow, laneGap + lanes.reduce((sum, lane) => sum + heightOf(lane), 0)),
    bars: placed.map(({ bar, lane }): ShipBar => ({ ...bar, top: tops[lane] ?? 0 })),
  };
}

function takeLane(lanes: Lane[], left: number, right: number, lines: number) {
  const index = lanes.findIndex((lane) => lane.right + besideGap <= left);
  const lane = lanes[index];
  if (!lane) {
    return lanes.push({ right, lines }) - 1;
  }
  lane.right = right;
  lane.lines = Math.max(lane.lines, lines);
  return index;
}

function heightOf(lane: Lane) {
  return shipHeight + lane.lines * lineHeight + laneGap;
}

function toRem(percent: number) {
  return (percent / 100) * chartWidth;
}
