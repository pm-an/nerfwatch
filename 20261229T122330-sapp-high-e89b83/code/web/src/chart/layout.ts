import type { Berth } from '../api/schema';
import type { Bar } from './bars';

/** All sizes are in rem, so that the chart grows with the text. */
export const CHART_WIDTH = 54;
export const BAR_HEIGHT = 1.875;
export const LABEL_HEIGHT = 1.25;
const LANE_GAP = 0.75;
const ROW_HEIGHT = 5.5;
const NARROWEST_BAR = 1.5;
const WIDEST_LABEL = 21;
const LABEL_FONT = 0.8125;
const LABEL_GAP = 0.75;

export interface PlacedBar {
  bar: Bar;
  /** Shares of the period. */
  left: number;
  width: number;
  /** Shares of the bar. */
  stayLeft: number;
  stayWidth: number;
  startsBefore: boolean;
  endsAfter: boolean;
  label: { line: number; lines: number; isAtEnd: boolean; hasLeader: boolean };
}

export interface Lane {
  bars: PlacedBar[];
  height: number;
}

export interface Row {
  berth: Berth;
  lanes: Lane[];
  height: number;
}

interface Extent {
  from: number;
  to: number;
}

interface TakenLabel extends Extent {
  first: number;
  last: number;
}

function touches(one: Extent, other: Extent): boolean {
  return one.from < other.to && other.from < one.to;
}

/** An upper bound for the common text fonts: a label may get too much room, never too little. */
function letterWidth(letter: string): number {
  if (/[mwMW@%]/.test(letter)) {
    return 1.05;
  }
  if (/[A-Z0-9]/.test(letter)) {
    return 0.9;
  }
  return /[ -~]/.test(letter) ? 0.68 : 1.4;
}

function textWidth(text: string): number {
  return Array.from(text, letterWidth).reduce((width, letter) => width + letter, 0) * LABEL_FONT;
}

/**
 * Where a bar lies when the chart has its smallest width. In a wider chart the bars move apart and the labels keep
 * their size, so what does not touch here never touches.
 */
function extentOf({ left, width }: Pick<PlacedBar, 'left' | 'width'>): Extent {
  const from = Math.min(left * CHART_WIDTH, CHART_WIDTH - NARROWEST_BAR);
  return { from, to: from + Math.max(width * CHART_WIDTH, NARROWEST_BAR) };
}

function placeInPeriod(bar: Bar, start: number, end: number): Omit<PlacedBar, 'label'> | undefined {
  const [from, to] = [bar.arrival - bar.transit, bar.departure + bar.transit];
  if (from >= end || to <= start) {
    return undefined;
  }
  const limit = (at: number) => Math.min(Math.max(at, start), end);
  const [visibleFrom, visibleTo] = [limit(from), limit(to)];
  const length = visibleTo - visibleFrom;
  return {
    bar,
    left: (visibleFrom - start) / (end - start),
    width: length / (end - start),
    stayLeft: (limit(bar.arrival) - visibleFrom) / length,
    stayWidth: (limit(bar.departure) - limit(bar.arrival)) / length,
    startsBefore: from < start,
    endsAfter: to > end,
  };
}

function placeLabel(place: Omit<PlacedBar, 'label'>, taken: TakenLabel[]): PlacedBar['label'] {
  const { from, to } = extentOf(place);
  const fullWidth = textWidth(place.bar.vessel);
  const width = Math.min(fullWidth, WIDEST_LABEL) + LABEL_GAP;
  const lines = Math.ceil(fullWidth / WIDEST_LABEL);
  // A label that would leave the chart ends with its bar instead of starting with it.
  const isAtEnd = from + width > CHART_WIDTH;
  const extent = isAtEnd ? { from: to - width, to } : { from, to: from + width };
  const anchor = isAtEnd ? to : from;
  const isFree = (line: number) => taken.every((label) => !touches(extent, label) || line > label.last || line + lines - 1 < label.first);
  let line = 0;
  while (!isFree(line)) {
    line++;
  }
  const hasLeader = line > 0 && taken.every((label) => label.first >= line || anchor < label.from || anchor > label.to);
  taken.push({ ...extent, first: line, last: line + lines - 1 });
  return { line, lines, isAtEnd, hasLeader };
}

/** From right to left, so that the line from a bar down to its label passes no other label. */
function placeLabels(places: Omit<PlacedBar, 'label'>[]): Lane {
  const taken: TakenLabel[] = [];
  const bars = places.toSorted((one, other) => other.left - one.left).map((place) => ({ ...place, label: placeLabel(place, taken) }));
  const lines = Math.max(0, ...taken.map((label) => label.last + 1));
  return { bars: bars.toReversed(), height: BAR_HEIGHT + lines * LABEL_HEIGHT + LANE_GAP };
}

/** Previews can cover a planned stay, so every berth has as many lanes as bars lie on top of each other. */
function splitLanes(places: Omit<PlacedBar, 'label'>[]): Omit<PlacedBar, 'label'>[][] {
  const lanes: Omit<PlacedBar, 'label'>[][] = [];
  for (const place of places) {
    const lane = lanes.find((others) => !others.some((other) => touches(extentOf(other), extentOf(place))));
    if (lane) {
      lane.push(place);
    } else {
      lanes.push([place]);
    }
  }
  return lanes;
}

export function layoutRows(berths: Berth[], bars: Bar[], start: number, end: number): Row[] {
  return berths.map((berth) => {
    const places = bars
      .filter((bar) => bar.berth === berth.code)
      .toSorted((one, other) => Number(one.isPreview) - Number(other.isPreview) || one.arrival - other.arrival)
      .flatMap((bar) => placeInPeriod(bar, start, end) ?? []);
    const lanes = splitLanes(places).map(placeLabels);
    return { berth, lanes, height: Math.max(ROW_HEIGHT, lanes.reduce((height, lane) => height + lane.height, LANE_GAP)) };
  });
}
