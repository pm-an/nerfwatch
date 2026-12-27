/** Places things with a name on lanes, so that no name is ever on top of another. */

/** The chart is at least this wide, in rem. On a wider one an hour takes more room and a name keeps its size. */
export const CHART_WIDTH = 54;
export const CHART_HOURS = 48;
const HOUR_WIDTH = CHART_WIDTH / CHART_HOURS;
const GAP = 0.5;

/** Widths of characters in the note size, in rem, taken from a wide typeface so that every typeface fits. */
const NOTE_SIZE = 0.8125;
const NARROW = /[ .,:;'|!iIjlft()[\]/-]/;
const WIDE = /[\p{Lu}\p{N}mw]/u;
const LATIN = /[\p{Script=Latin}\p{N}\p{P}\p{Zs}]/u;

export function textWidth(text: string): number {
  const ems = Array.from(text, (character) => {
    if (!LATIN.test(character) || /[WM@%—]/.test(character)) {
      return 1.1;
    }
    if (NARROW.test(character)) {
      return 0.42;
    }
    return WIDE.test(character) ? 0.84 : 0.66;
  });
  return ems.reduce((sum, em) => sum + em, 0) * NOTE_SIZE;
}

export interface Named {
  /** Hours from the start of the chart, within it. */
  from: number;
  to: number;
  text: string;
}

export interface Placed<T> {
  item: T;
  /** Hours from the start of the chart to the start of the thing with its name. */
  start: number;
  /** Hours from there to the start of the thing itself. */
  offset: number;
  /** Whether the thing is so close to the end of the chart that its name may have to start before it. */
  endsWithChart: boolean;
  /** Width of the name in rem. A longer name wraps. */
  width: number;
}

export function placeOnLanes<T extends Named>(items: readonly T[], widestText: number): Placed<T>[][] {
  const lanes: { end: number; placed: Placed<T>[] }[] = [];
  for (const item of items.toSorted((one, other) => one.from - other.from)) {
    const width = Math.min(textWidth(item.text), widestText);
    const start = Math.max(Math.min(item.from, CHART_HOURS - width / HOUR_WIDTH), 0);
    const end = Math.max(item.to, start + width / HOUR_WIDTH) + GAP;
    const placed = { item, start, offset: item.from - start, endsWithChart: start < item.from, width };
    const lane = lanes.find((candidate) => candidate.end <= start);
    if (lane) {
      lane.placed.push(placed);
      lane.end = end;
    } else {
      lanes.push({ end, placed: [placed] });
    }
  }
  return lanes.map((lane) => lane.placed);
}
