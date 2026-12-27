import type { Berth, BoardResponse, CallResponse } from '../api/schema';
import { formatClock, formatDay, formatTime, hour, minute, startOfDay } from '../shared/time';
import { packLines, textWidth, type Extent } from './labels';
import { coveredPart, heightAt, isHighWater, neededTide, nextHighWater, passageWindows, readTides, rulesAt, type Span, type Tide } from './tide';

/** The chart is at least this wide and scrolls when there is less room. Labels that fit at this width fit at every larger one. */
export const chartWidth = 960;

const lineHeight = 52;
const rowPadding = 8;
const smallestRow = 100;
const tickStep = 3 * hour;
const toneStep = hour;
const curveStep = 10 * minute;
const curveHeight = 100;

export type BarKind = 'planned' | 'preview' | 'proposed';

export interface Placement {
  call: CallResponse;
  berth: string;
  arrival: number;
  kind: BarKind;
}

/** Where something stands on the time axis, in percent of the width. */
export interface Position {
  left: number;
  width: number;
}

export interface Bar {
  key: string;
  callId: string;
  vessel: string;
  berth: string;
  arrival: string;
  kind: BarKind;
  top: number;
  whole: Position;
  /** The stay inside the whole, in percent of the whole. */
  stay: Position;
  labelShift: number;
}

export interface Row {
  berth: Berth;
  height: number;
  water: string;
  bars: Bar[];
}

export interface Mark {
  key: number;
  left: number;
  label: string;
}

export interface TideMark extends Mark {
  isHigh: boolean;
  labelShift: number;
}

export interface TideDrawing {
  line: string;
  area: string;
  neededAt: number | undefined;
  marks: TideMark[];
  next: { height: string; time: string } | undefined;
}

export interface Chart {
  rows: Row[];
  closures: (Position & { key: string; reason: string; from: string; to: string })[];
  /** The dark parts of the scale along the time axis. */
  scale: Position[];
  hours: Mark[];
  days: Mark[];
  windows: Position[];
  windowTexts: { from: string; to: string }[];
  tide: TideDrawing | undefined;
}

export interface ChartInput {
  board: BoardResponse;
  period: Span;
  now: number;
  selected: CallResponse | undefined;
  previews: Placement[];
}

const twoDigits = new Intl.NumberFormat('en', { minimumFractionDigits: 1, maximumFractionDigits: 2 });

function share(period: Span, time: number): number {
  return ((time - period.from) / (period.to - period.from)) * 100;
}

function overlaps(span: Span, period: Span): boolean {
  return span.from < period.to && span.to > period.from;
}

/** The part of a span inside another one, in percent of the other one. */
function positionIn(outer: Span, span: Span): Position {
  const left = share(outer, Math.max(span.from, outer.from));
  return { left, width: Math.max(0, share(outer, Math.min(span.to, outer.to)) - left) };
}

function clip(span: Span, period: Span): Span {
  return { from: Math.max(span.from, period.from), to: Math.min(span.to, period.to) };
}

/** How far a label moves left so that it does not run out of the chart, in pixels at the smallest width. */
function shiftInside(left: number, width: number): number {
  return Math.max(0, Math.min(left, left + width - chartWidth));
}

function spansOf(placement: Placement, board: BoardResponse): { whole: Span; stay: Span } {
  const transit = (rulesAt(board.rules, placement.arrival)?.transitMinutes ?? 0) * minute;
  const departure = placement.arrival + placement.call.stayMinutes * minute;
  return { stay: { from: placement.arrival, to: departure }, whole: { from: placement.arrival - transit, to: departure + transit } };
}

function plannedPlacements(board: BoardResponse): Placement[] {
  return board.calls.flatMap((call) =>
    call.status === 'Planned' && call.plannedBerth !== null && call.plannedArrival !== null
      ? [{ call, berth: call.plannedBerth, arrival: Date.parse(call.plannedArrival), kind: 'planned' as const }]
      : [],
  );
}

function buildBars(placements: Placement[], board: BoardResponse, period: Span): { bars: Bar[]; lines: number } {
  const drawn = placements
    .map((placement) => ({ placement, ...spansOf(placement, board) }))
    .filter(({ whole }) => overlaps(whole, period))
    .map((item) => {
      const visible = clip(item.whole, period);
      const whole = positionIn(period, visible);
      const left = (whole.left / 100) * chartWidth;
      const label = textWidth(item.placement.call.vesselName);
      const labelShift = shiftInside(left, label);
      const extent: Extent = {
        left: left - labelShift,
        right: Math.max(left + (whole.width / 100) * chartWidth, left - labelShift + label),
      };
      return { ...item, visible, whole, labelShift, extent };
    });
  const lines = packLines(drawn.map(({ extent }) => extent));
  const bars = drawn.map(({ placement, visible, stay, whole, labelShift }, index) => ({
    key: `${placement.kind}-${placement.call.id}`,
    callId: placement.call.id,
    vessel: placement.call.vesselName,
    berth: placement.berth,
    arrival: formatTime(placement.arrival),
    kind: placement.kind,
    top: rowPadding + (lines[index] ?? 0) * lineHeight,
    whole,
    stay: positionIn(visible, clip(stay, visible)),
    labelShift,
  }));
  return { bars, lines: Math.max(0, ...lines) + 1 };
}

/** Depth as tone: the deeper the water at the berth, the darker its lane. */
function buildWater(berth: Berth, berths: Berth[], tides: Tide[], period: Span): string {
  const depths = berths.map((other) => other.depth);
  const heights = tides.map((tide) => tide.height);
  const shallowest = Math.min(...depths) + Math.min(...heights);
  const deepest = Math.max(...depths) + Math.max(...heights);
  const stops: string[] = [];
  for (let at = period.from; at <= period.to; at += toneStep) {
    const height = heightAt(tides, at);
    const tone = height === undefined ? undefined : Math.round(((berth.depth + height - shallowest) / (deepest - shallowest || 1)) * 100);
    const colour = tone === undefined ? 'var(--color-paper-raised)' : `color-mix(in srgb, var(--color-water) ${String(tone)}%, var(--color-water-shallow))`;
    stops.push(`${colour} ${String(share(period, at))}%`);
  }

  return `linear-gradient(to right, ${stops.join(', ')})`;
}

function buildTicks(period: Span): { hours: Mark[]; days: Mark[] } {
  const hours: Mark[] = [];
  const days: Mark[] = [];
  const lastLabel = period.to - tickStep;
  for (let at = Math.ceil(period.from / tickStep) * tickStep; at <= lastLabel; at += tickStep) {
    hours.push({ key: at, left: share(period, at), label: formatClock(at) });
    if (at === startOfDay(at)) {
      days.push({ key: at, left: share(period, at), label: formatDay(at) });
    }
  }

  const firstMidnight = days[0]?.key ?? Infinity;
  if (firstMidnight - period.from >= tickStep) {
    days.unshift({ key: period.from, left: 0, label: formatDay(period.from) });
  }

  return { hours, days };
}

function buildScale(period: Span): Position[] {
  const parts: Position[] = [];
  for (let at = Math.floor(period.from / (2 * tickStep)) * 2 * tickStep; at < period.to; at += 2 * tickStep) {
    if (at + tickStep > period.from) {
      parts.push(positionIn(period, { from: at, to: at + tickStep }));
    }
  }

  return parts;
}

function buildTide(tides: Tide[], period: Span, now: number, needed: number | undefined): TideDrawing | undefined {
  const covered = coveredPart(tides, period);
  if (!covered) {
    return undefined;
  }

  const heights = tides.map((tide) => tide.height);
  const lowest = Math.min(0, ...heights);
  const highest = Math.max(...heights);
  const toY = (height: number) => curveHeight - ((height - lowest) / (highest - lowest || 1)) * curveHeight;
  const pointAt = (time: number, y: number) => `${String(share(period, time))},${String(y)}`;
  const points: string[] = [];
  for (let at = covered.from; at < covered.to + curveStep; at += curveStep) {
    const time = Math.min(at, covered.to);
    points.push(pointAt(time, toY(heightAt(tides, time) ?? 0)));
  }

  const line = `M${points.join('L')}`;
  const next = nextHighWater(tides, Math.max(now < period.to ? now : period.from, period.from));
  return {
    line,
    area: `${line}L${pointAt(covered.to, curveHeight)}L${pointAt(covered.from, curveHeight)}Z`,
    neededAt: needed !== undefined && needed > lowest && needed < highest ? toY(needed) : undefined,
    marks: tides.flatMap((tide, index) => {
      if (tide.at < period.from || tide.at >= period.to) {
        return [];
      }

      const left = share(period, tide.at);
      const label = `${twoDigits.format(tide.height)} m ${formatClock(tide.at)}`;
      return [{ key: tide.at, left, label, isHigh: isHighWater(tides, index), labelShift: shiftInside((left / 100) * chartWidth, textWidth(label)) }];
    }),
    next: next && { height: twoDigits.format(next.height), time: formatTime(next.at) },
  };
}

function buildClosures(board: BoardResponse, period: Span): Chart['closures'] {
  return board.closures
    .map((closure) => ({ closure, span: { from: Date.parse(closure.from), to: Date.parse(closure.to) } }))
    .filter(({ span }) => overlaps(span, period))
    .map(({ closure, span }) => ({
      key: closure.id,
      reason: closure.reason,
      from: formatTime(span.from),
      to: formatTime(span.to),
      ...positionIn(period, span),
    }));
}

export function buildChart({ board, period, now, selected, previews }: ChartInput): Chart {
  const tides = readTides(board.tides);
  const placements = [...plannedPlacements(board), ...previews];
  const windows = selected ? passageWindows(tides, board.rules, selected, period) : [];
  const rules = rulesAt(board.rules, period.from);
  return {
    rows: board.berths.map((berth) => {
      const { bars, lines } = buildBars(placements.filter((placement) => placement.berth === berth.code), board, period);
      return {
        berth,
        bars,
        height: Math.max(smallestRow, lines * lineHeight + 2 * rowPadding),
        water: buildWater(berth, board.berths, tides, period),
      };
    }),
    closures: buildClosures(board, period),
    scale: buildScale(period),
    ...buildTicks(period),
    windows: windows.map((window) => positionIn(period, window)),
    windowTexts: windows.map((window) => ({ from: formatTime(window.from), to: formatTime(window.to) })),
    tide: buildTide(tides, period, now, selected && rules ? neededTide(rules, selected) : undefined),
  };
}
