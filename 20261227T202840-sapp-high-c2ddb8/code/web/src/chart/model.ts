import type { Berth, Board, Call, Slot } from '../api/client';
import { i18next } from '../i18n';
import { formatClock, formatDay, formatMoment, HOUR } from '../shared/time';
import { CHART_HOURS, placeOnLanes, type Named, type Placed } from './lanes';
import { highWaters, neededTide, passableSpans, rulesAt, tideHeight, tideMarks, type Span, type TideMark } from './tide';

const LONGEST_NAME = 26;
const LONGEST_REASON = 16;
const TIDE_STEP = HOUR / 4;
const TICK = 6 * HOUR;
/** Room for the text of a tick, in hours. */
const TICK_TEXT = 2.5;

export interface Proposal {
  call: Call;
  slot: Slot;
}

export interface Bar extends Named {
  key: string;
  callId: string;
  proposed: boolean;
  chosen: boolean;
  berth: string;
  arrival: string;
  /** Hours in view of the way in, the stay and the way out. */
  inbound: number;
  stay: number;
  outbound: number;
}

export interface BerthRow {
  berth: Berth;
  lanes: Placed<Bar>[][];
  /** The depth of the water through time, from 0 for the least to 1 for the most in the harbour. */
  tones: { hour: number; tone: number }[];
}

export interface TideDrawing {
  /** Points as hours and a height from 0 to 1. */
  line: { hour: number; level: number }[];
  /** The level the chosen ship needs in the channel, or null when none is chosen or every tide is enough. */
  needed: number | null;
  next: TideMark | null;
}

export interface Chart {
  ticks: { hour: number; text: string; newDay: boolean }[];
  tide: TideDrawing;
  highWaters: Placed<Named & { key: string }>[][];
  passable: { spans: Span[]; hours: { from: number; to: number }[]; vessel: string } | null;
  closed: { key: string; from: number; to: number }[];
  closures: Placed<Named & { key: string }>[][];
  berths: BerthRow[];
}

interface ChartInput {
  board: Board;
  start: number;
  now: number;
  chosen: Call | null;
  proposals: readonly Proposal[];
}

const hoursWithin = (from: number, to: number) =>
  Math.max(Math.min(to, CHART_HOURS) - Math.max(from, 0), 0);

function barOf(board: Board, call: Call, slot: Slot, start: number, looks: Pick<Bar, 'proposed' | 'chosen'>): Bar | null {
  const arrival = Date.parse(slot.arrival);
  const transit = (rulesAt(board.rules, arrival)?.transitMinutes ?? 0) / 60;
  const arrives = (arrival - start) / HOUR;
  const leaves = arrives + call.stayMinutes / 60;
  if (hoursWithin(arrives - transit, leaves + transit) === 0) {
    return null;
  }
  return {
    ...looks,
    key: `${looks.proposed ? 'proposed' : 'planned'}-${call.id}`,
    callId: call.id,
    text: call.vesselName,
    berth: slot.berth,
    arrival: formatMoment(arrival),
    from: Math.max(arrives - transit, 0),
    to: Math.min(leaves + transit, CHART_HOURS),
    inbound: hoursWithin(arrives - transit, arrives),
    stay: hoursWithin(arrives, leaves),
    outbound: hoursWithin(leaves, leaves + transit),
  };
}

function barsOf({ board, start, chosen, proposals }: ChartInput): Bar[] {
  const planned = board.calls.map((call) =>
    call.status === 'Planned' && call.plannedBerth !== null && call.plannedArrival !== null
      ? barOf(board, call, { berth: call.plannedBerth, arrival: call.plannedArrival }, start, { proposed: false, chosen: call.id === chosen?.id })
      : null,
  );
  const proposed = proposals.map(({ call, slot }) => barOf(board, call, slot, start, { proposed: true, chosen: call.id === chosen?.id }));
  return [...planned, ...proposed].filter((bar) => bar !== null);
}

function samples(marks: readonly TideMark[], start: number): { hour: number; height: number }[] {
  const steps = Array.from({ length: (CHART_HOURS * HOUR) / TIDE_STEP + 1 }, (_, index) => index * TIDE_STEP);
  return steps.flatMap((step) => {
    const height = tideHeight(marks, start + step);
    return height === null ? [] : [{ hour: step / HOUR, height }];
  });
}

function scale(values: readonly number[]): (value: number) => number {
  const lowest = Math.min(...values);
  const range = Math.max(...values) - lowest;
  return (value) => (range > 0 ? (value - lowest) / range : 0.5);
}

function drawTide({ board, start, now, chosen }: ChartInput, marks: readonly TideMark[]): TideDrawing {
  const heights = samples(marks, start);
  const level = scale(marks.map((mark) => mark.height));
  const needed = chosen ? neededTide(chosen, board.rules, start) : null;
  const neededLevel = needed === null ? null : level(needed);
  const inView = now > start && now < start + CHART_HOURS * HOUR ? now : start;
  return {
    line: heights.map(({ hour, height }) => ({ hour, level: level(height) })),
    needed: neededLevel !== null && neededLevel > 0 ? Math.min(neededLevel, 1) : null,
    next: highWaters(marks).find((mark) => mark.at >= inView) ?? null,
  };
}

function berthRows(input: ChartInput, marks: readonly TideMark[]): BerthRow[] {
  const { board, start } = input;
  const bars = barsOf(input);
  const heights = samples(marks, start).filter((_, index) => index % 4 === 0);
  const tone = scale(board.berths.flatMap((berth) => heights.map(({ height }) => berth.depth + height)));
  return board.berths.map((berth) => ({
    berth,
    lanes: placeOnLanes(bars.filter((bar) => bar.berth === berth.code), LONGEST_NAME),
    tones: heights.map(({ hour, height }) => ({ hour, tone: tone(berth.depth + height) })),
  }));
}

function ticksFrom(start: number): Chart['ticks'] {
  const first = Math.ceil(start / TICK) * TICK;
  return Array.from({ length: CHART_HOURS / 6 }, (_, index) => first + index * TICK)
    .map((at) => ({ at, hour: (at - start) / HOUR, newDay: formatClock(at) === '00:00' }))
    .filter(({ hour }) => hour <= CHART_HOURS - TICK_TEXT)
    .map(({ at, hour, newDay }) => ({ hour, newDay, text: newDay ? formatDay(at) : formatClock(at) }));
}

function highWatersFrom(marks: readonly TideMark[], start: number): Chart['highWaters'] {
  const seen = highWaters(marks).filter((mark) => mark.at >= start && mark.at < start + CHART_HOURS * HOUR);
  return placeOnLanes(
    seen.map(({ at, height }) => {
      const hour = (at - start) / HOUR;
      return { key: String(at), from: hour, to: hour, text: i18next.t('board.highWater', { height, time: formatClock(at) }) };
    }),
    LONGEST_REASON,
  );
}

export function drawChart(input: ChartInput): Chart {
  const { board, start, chosen } = input;
  const marks = tideMarks(board.tides);
  const end = start + CHART_HOURS * HOUR;
  const closed = board.closures
    .map((closure) => ({
      key: closure.id,
      text: closure.reason,
      from: Math.max((Date.parse(closure.from) - start) / HOUR, 0),
      to: Math.min((Date.parse(closure.to) - start) / HOUR, CHART_HOURS),
    }))
    .filter(({ from, to }) => to > from);
  const spans = chosen ? passableSpans(chosen, board.rules, marks, { from: start, to: end }) : [];
  return {
    ticks: ticksFrom(start),
    tide: drawTide(input, marks),
    highWaters: highWatersFrom(marks, start),
    passable: chosen && {
      spans,
      hours: spans.map(({ from, to }) => ({ from: (from - start) / HOUR, to: (to - start) / HOUR })),
      vessel: chosen.vesselName,
    },
    closed,
    closures: placeOnLanes(closed, LONGEST_REASON),
    berths: berthRows(input, marks),
  };
}
