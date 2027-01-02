import type { Berth, Board, Call, Rules } from '../api/client';
import { HOUR_MS, MINUTE_MS, PERIOD_MS } from '../shared/time';
import { channelWindows, highWaters, rulesAt, tideHeight, toMoments, type Moment } from './tide';

/** The narrowest the chart is drawn, in pixels. Anything that fits at this width fits at every wider one. */
export const CHART_WIDTH = 704;
const LEAST_BAR = (24 / CHART_WIDTH) * 100;
// No glyph of the body fonts is wider than this at the size of a ship's name.
const GLYPH_WIDTH = 14;
const TICK_MS = 6 * HOUR_MS;
const LAST_TICK = 92;
const CURVE_MS = 20 * MINUTE_MS;

export interface Extent {
  left: number;
  width: number;
}

export interface Stay {
  callId: string;
  vessel: string;
  berth: string;
  arrival: number;
  stayMinutes: number;
  kind: 'planned' | 'preview' | 'proposed';
}

export interface Bar extends Stay {
  extent: Extent;
  transits: Extent[];
}

export interface BerthRow {
  berth: Berth;
  lanes: Bar[][];
}

export interface ChartModel {
  ticks: { at: number; left: number; newDay: boolean }[];
  rows: BerthRow[];
  closures: { id: string; reason: string; extent: Extent }[];
  tide: { line: string; area: string; water: { left: number; depth: number }[]; highs: number[]; nextHigh: Moment | undefined };
  windows: { vessel: string; extents: Extent[] } | null;
}

const percent = (from: number, time: number) => ((time - from) / PERIOD_MS) * 100;

function clip(from: number, start: number, end: number): Extent | null {
  const left = Math.max(0, percent(from, start));
  const right = Math.min(100, percent(from, end));
  return right > left ? { left, width: right - left } : null;
}

/** A bar for a stay whose visit, transits included, touches the period; otherwise null. */
function barFor(stay: Stay, from: number, rules: readonly Rules[]): Bar | null {
  const departure = stay.arrival + stay.stayMinutes * MINUTE_MS;
  const transit = (rulesAt(rules, stay.arrival)?.transitMinutes ?? 0) * MINUTE_MS;
  if (!clip(from, stay.arrival - transit, departure + transit)) {
    return null;
  }
  const left = Math.min(100 - LEAST_BAR, Math.max(0, percent(from, stay.arrival)));
  const width = Math.max(LEAST_BAR, Math.min(100, percent(from, departure)) - left);
  const transits = [clip(from, stay.arrival - transit, stay.arrival), clip(from, departure, departure + transit)];
  return { ...stay, extent: { left, width }, transits: transits.filter((span) => span !== null) };
}

/** What a bar and the name above it take of a lane. */
function reach(bar: Bar) {
  const name = Math.min(100, ((bar.vessel.length * GLYPH_WIDTH + 8) / CHART_WIDTH) * 100);
  const spans = [bar.extent, ...bar.transits, { left: Math.min(bar.extent.left, 100 - name), width: name }];
  return { start: Math.min(...spans.map((span) => span.left)), end: Math.max(...spans.map((span) => span.left + span.width)) };
}

/** Puts bars side by side where neither bars nor names can touch, and on further lanes otherwise. */
export function toLanes(bars: readonly Bar[]): Bar[][] {
  const lanes: { end: number; bars: Bar[] }[] = [];
  for (const bar of [...bars].sort((a, b) => a.arrival - b.arrival)) {
    const { start, end } = reach(bar);
    const lane = lanes.find((candidate) => candidate.end < start);
    if (lane) {
      lane.bars.push(bar);
      lane.end = end;
    } else {
      lanes.push({ end, bars: [bar] });
    }
  }
  return lanes.map((lane) => lane.bars);
}

function ticksFrom(from: number) {
  const first = Math.ceil(from / TICK_MS) * TICK_MS;
  return Array.from({ length: PERIOD_MS / TICK_MS }, (_, index) => {
    const at = first + index * TICK_MS;
    return { at, left: percent(from, at), newDay: index === 0 || at % (24 * HOUR_MS) === 0 };
  }).filter((tick) => tick.left <= LAST_TICK);
}

function tideModel(points: readonly Moment[], from: number, now: number): ChartModel['tide'] {
  const top = Math.max(1, ...points.map((point) => point.height)) * 1.1;
  const curve = Array.from({ length: PERIOD_MS / CURVE_MS + 1 }, (_, index) => from + index * CURVE_MS).flatMap((time) => {
    const height = tideHeight(points, time);
    return height === null ? [] : [{ left: percent(from, time), depth: Math.max(0, height / top) }];
  });
  const line = curve
    .map((point, index) => `${index === 0 ? 'M' : 'L'}${(point.left * 10).toFixed(1)} ${(100 - point.depth * 100).toFixed(1)}`)
    .join(' ');
  const first = curve[0];
  const last = curve.at(-1);
  const highs = highWaters(points);
  const reference = now > from && now < from + PERIOD_MS ? now : from;
  return {
    line,
    area: first && last ? `${line} L${String(last.left * 10)} 100 L${String(first.left * 10)} 100 Z` : '',
    water: curve.filter((_, index) => index % 6 === 0),
    highs: highs.map((high) => percent(from, high.at)).filter((left) => left >= 0 && left <= 100),
    nextHigh: highs.find((high) => high.at >= reference),
  };
}

const plannedStays = (calls: readonly Call[]): Stay[] =>
  calls.flatMap((call): Stay[] =>
    call.status === 'Planned' && call.plannedBerth !== null && call.plannedArrival !== null
      ? [{ callId: call.id, vessel: call.vesselName, berth: call.plannedBerth, arrival: Date.parse(call.plannedArrival), stayMinutes: call.stayMinutes, kind: 'planned' }]
      : [],
  );

export function chartModel(board: Board, from: number, extra: readonly Stay[], selected: Call | undefined, now: number): ChartModel {
  const points = toMoments(board.tides);
  const bars = [...plannedStays(board.calls), ...extra].flatMap((stay) => barFor(stay, from, board.rules) ?? []);
  const windows = selected ? channelWindows(points, board.rules, selected, from, from + PERIOD_MS) : [];
  return {
    ticks: ticksFrom(from),
    rows: board.berths.map((berth) => ({ berth, lanes: toLanes(bars.filter((bar) => bar.berth === berth.code)) })),
    closures: board.closures.flatMap((closure) => {
      const extent = clip(from, Date.parse(closure.from), Date.parse(closure.to));
      return extent ? [{ id: closure.id, reason: closure.reason, extent }] : [];
    }),
    tide: tideModel(points, from, now),
    windows: selected ? { vessel: selected.vesselName, extents: windows.flatMap((span) => clip(from, span.from, span.to) ?? []) } : null,
  };
}
