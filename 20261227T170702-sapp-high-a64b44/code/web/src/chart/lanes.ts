import { HOUR, type Period } from '../shared/time';

/**
 * How much time a text beside a bar may cover. The chart is at least 60rem wide, so this is at least 10rem.
 * The chart needs no text measurements this way: longer texts take more lines.
 */
const LABEL_SPAN = 8 * HOUR;

/** A part of the chart, as percentages of what it lies in. */
export interface Extent {
  left: number;
  width: number;
}


/** The visible part of a stretch of time, or undefined when it is outside. */
export function clip(stretch: Period, view: Period): Period | undefined {
  const from = Math.max(stretch.from, view.from);
  const to = Math.min(stretch.to, view.to);
  return from < to ? { from, to } : undefined;
}

export const extentIn = (part: Period, whole: Period): Extent => ({
  left: (100 * (part.from - whole.from)) / (whole.to - whole.from),
  width: (100 * (part.to - part.from)) / (whole.to - whole.from),
});

/** The time that a bar covers together with the text beside it, kept inside the view. */
export function withLabel(bar: Period, view: Period): Period {
  const from = Math.max(view.from, Math.min(bar.from, view.to - LABEL_SPAN));
  return { from, to: Math.min(view.to, Math.max(bar.to, from + LABEL_SPAN)) };
}

/** Spreads items over as few lines as needed, so that no two on a line touch. */
export function packLanes<T extends { span: Period }>(items: T[]): T[][] {
  const lanes: T[][] = [];
  for (const item of items.toSorted((one, other) => one.span.from - other.span.from)) {
    const lane = lanes.find((candidate) => (candidate.at(-1)?.span.to ?? 0) <= item.span.from);
    if (lane) {
      lane.push(item);
    } else {
      lanes.push([item]);
    }
  }
  return lanes;
}
