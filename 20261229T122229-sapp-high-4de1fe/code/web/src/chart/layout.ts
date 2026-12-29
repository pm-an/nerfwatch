import type { Berth, Board, Call, Closure, Rules } from '../api/client';
import { formatDay, formatClock, HOUR, parseTime, PERIOD, MINUTE } from '../shared/time';
import { rulesAt } from '../shared/water';

export type BarKind = 'planned' | 'proposed' | 'suggested';

/** A stay to draw: one the harbour has, or one that is only offered. */
export interface Stay {
  call: Call;
  kind: BarKind;
  berth: string;
  arrival: number;
}

export interface Span {
  left: number;
  width: number;
}

/** Where a label hangs, so that it grows towards the middle of the chart and is never cut off at an edge. */
export interface Anchor {
  side: 'start' | 'end';
  offset: number;
}

export interface Bar {
  key: string;
  callId: string;
  vesselName: string;
  kind: BarKind;
  berth: string;
  arrival: number;
  stay: Span;
  transits: Span[];
  label: Anchor;
}

export type Depth = 'deep' | 'middle' | 'shallow';

export interface BerthRow {
  berth: Berth;
  depth: Depth;
  bars: Bar[];
}

export interface ClosureMark {
  id: string;
  reason: string;
  span: Span;
  label: Anchor;
}

export interface Tick {
  position: number;
  day: string | undefined;
  clock: string;
}

const TICK_EVERY = 6 * HOUR;

export const positionOf = (time: number, from: number) => ((time - from) / PERIOD) * 100;

function clip(start: number, end: number, from: number): Span {
  const left = Math.min(Math.max(positionOf(start, from), 0), 100);
  const right = Math.min(Math.max(positionOf(end, from), 0), 100);
  return { left, width: right - left };
}

const anchor = (span: Span): Anchor =>
  span.left <= 50 ? { side: 'start', offset: span.left } : { side: 'end', offset: 100 - span.left - span.width };

export const plannedStays = (calls: readonly Call[]): Stay[] =>
  calls.flatMap((call) =>
    call.status === 'Planned' && call.plannedBerth !== null && call.plannedArrival !== null
      ? [{ call, kind: 'planned' as const, berth: call.plannedBerth, arrival: parseTime(call.plannedArrival) ?? 0 }]
      : [],
  );

function visitOf(stay: Stay, rules: readonly Rules[]) {
  const transit = (rulesAt(rules, stay.arrival)?.transitMinutes ?? 0) * MINUTE;
  const departure = stay.arrival + stay.call.stayMinutes * MINUTE;
  return { start: stay.arrival - transit, departure, end: departure + transit };
}

/** Whether the stay or one of its transits reaches into the period that starts at `from`. */
export function isInView(stay: Stay, rules: readonly Rules[], from: number): boolean {
  const { start, end } = visitOf(stay, rules);
  return start < from + PERIOD && end > from;
}

function toBar(stay: Stay, rules: readonly Rules[], from: number): Bar {
  const { departure, start, end } = visitOf(stay, rules);
  const span = clip(stay.arrival, departure, from);
  return {
    key: `${stay.kind}-${stay.call.id}`,
    callId: stay.call.id,
    vesselName: stay.call.vesselName,
    kind: stay.kind,
    berth: stay.berth,
    arrival: stay.arrival,
    stay: span,
    transits: [clip(start, stay.arrival, from), clip(departure, end, from)].filter((transit) => transit.width > 0),
    label: anchor(span),
  };
}

// As on a chart, the shallower the water the deeper its tint.
function depthOf(berth: Berth, berths: readonly Berth[]): Depth {
  const depths = berths.map((other) => other.depth);
  const [least, most] = [Math.min(...depths), Math.max(...depths)];
  const share = most > least ? (berth.depth - least) / (most - least) : 1;
  if (share > 2 / 3) {
    return 'deep';
  }
  return share > 1 / 3 ? 'middle' : 'shallow';
}

export function berthRows(board: Board, offered: readonly Stay[], from: number): BerthRow[] {
  const bars = [...plannedStays(board.calls), ...offered]
    .filter((stay) => isInView(stay, board.rules, from))
    .sort((a, b) => a.arrival - b.arrival)
    .map((stay) => toBar(stay, board.rules, from));
  return board.berths.map((berth) => ({
    berth,
    depth: depthOf(berth, board.berths),
    bars: bars.filter((bar) => bar.berth === berth.code),
  }));
}

export function closureMarks(closures: readonly Closure[], from: number): ClosureMark[] {
  return closures
    .map((closure) => ({ closure, start: parseTime(closure.from) ?? 0, end: parseTime(closure.to) ?? 0 }))
    .filter(({ start, end }) => start < from + PERIOD && end > from)
    .map(({ closure, start, end }) => {
      const span = clip(start, end, from);
      return { id: closure.id, reason: closure.reason, span, label: anchor(span) };
    });
}

export function ticks(from: number): Tick[] {
  const first = Math.ceil(from / TICK_EVERY) * TICK_EVERY;
  return Array.from({ length: PERIOD / TICK_EVERY }, (_, index) => first + index * TICK_EVERY)
    .filter((time) => time < from + PERIOD - TICK_EVERY / 2)
    .map((time, index) => ({
      position: positionOf(time, from),
      day: index === 0 || formatClock(time) === '00:00' ? formatDay(time) : undefined,
      clock: formatClock(time),
    }));
}
