import type { Interval } from './water';

/** A stretch of the time axis, in percent of the period. */
export interface Span {
  left: number;
  right: number;
}

/** The chart never gets narrower than this, so room for a name can be reserved as a share of it. */
export const CHART_WIDTH = 880;

const GLYPH_WIDTH = 13;
const LABEL_PADDING = 16;
const LANE_GAP = 0.5;

export function percent(at: number, period: Interval): number {
  return Math.min(100, Math.max(0, ((at - period.from) / (period.to - period.from)) * 100));
}

export function spanOf(stretch: Interval, period: Interval): Span {
  return { left: percent(stretch.from, period), right: percent(stretch.to, period) };
}

export interface Placed {
  /** The stretch that the drawing and its label take together. */
  extent: Span;
  /** The side of the extent the label starts from, chosen so that it has half the chart to run into. */
  anchor: 'start' | 'end';
}

export function placeLabel(drawing: Span, label: string): Placed {
  const room = Math.min(50, ((label.length * GLYPH_WIDTH + LABEL_PADDING) / CHART_WIDTH) * 100);
  return drawing.left <= 50
    ? { anchor: 'start', extent: { left: drawing.left, right: Math.max(drawing.right, drawing.left + room) } }
    : { anchor: 'end', extent: { left: Math.min(drawing.left, drawing.right - room), right: drawing.right } };
}

/** Sorts items into as few lanes as keep their extents apart. */
export function intoLanes<T extends Placed>(items: readonly T[]): T[][] {
  const lanes: T[][] = [];
  for (const item of [...items].sort((a, b) => a.extent.left - b.extent.left)) {
    const free = lanes.find((lane) => (lane.at(-1)?.extent.right ?? 0) + LANE_GAP <= item.extent.left);
    if (free) {
      free.push(item);
    } else {
      lanes.push([item]);
    }
  }
  return lanes;
}

/** The part of the outer span that the inner one covers, in percent of the outer one. */
export function within(inner: Span, outer: Span): Span {
  const width = outer.right - outer.left;
  return { left: ((inner.left - outer.left) / width) * 100, right: ((inner.right - outer.left) / width) * 100 };
}
