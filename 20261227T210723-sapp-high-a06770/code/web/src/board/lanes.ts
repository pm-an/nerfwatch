/** The time axis of every row of the chart: one column per five minutes of the period. */
export const COLUMNS = 576;

/** The narrowest the chart gets, in pixels, and a generous width of a character of a label. */
const NARROWEST = 896;
const CHARACTER = 8;
const PADDING = 16;

export interface Extent {
  /** Where the thing begins and ends, as parts of the period from 0 to 1. */
  start: number;
  end: number;
  label: string;
}

export interface Placed<T extends Extent> {
  item: T;
  lane: number;
  column: { from: number; to: number };
  /** Where the thing lies within its columns, in percent. */
  offset: number;
  width: number;
  /** A label that has no room after the thing's start begins or ends with the columns instead. */
  labelOffset: number;
  alignEnd: boolean;
}

function fit<T extends Extent>(item: T): Omit<Placed<T>, 'lane'> {
  const start = item.start * COLUMNS;
  const end = item.end * COLUMNS;
  const room = Math.min(COLUMNS, Math.ceil(((item.label.length * CHARACTER + PADDING) / NARROWEST) * COLUMNS));
  const from = Math.max(0, Math.min(Math.floor(start), COLUMNS - room));
  const to = Math.min(COLUMNS, Math.max(Math.ceil(end), from + room, from + 1));
  const percent = (columns: number) => (columns / (to - from)) * 100;
  const fits = start - from + room <= to - from;
  return {
    item,
    column: { from, to },
    offset: percent(start - from),
    width: percent(end - start),
    labelOffset: fits ? percent(start - from) : 0,
    // Only a thing that reaches into the far half is nearer to the end of its columns than to their start.
    alignEnd: !fits && end - from > (to - from) / 2,
  };
}

/** Puts things into lanes so that neither they nor their labels share a place. */
export function inLanes<T extends Extent>(items: readonly T[]): Placed<T>[] {
  const taken: number[] = [];
  return [...items]
    .sort((a, b) => a.start - b.start)
    .map((item) => {
      const fitted = fit(item);
      const free = taken.findIndex((until) => until <= fitted.column.from);
      const lane = free < 0 ? taken.length : free;
      taken[lane] = fitted.column.to;
      return { ...fitted, lane };
    });
}
