import { MINUTE, PERIOD } from '../shared/time';

/** The chart is never narrower than this; a wider one only moves things further apart. */
export const CHART_MIN_WIDTH = 896;

const LABEL_LINE = 18;
const BAR_ROOM = 26;
const LABEL_WIDEST = 440;
const GAP = 8;

export interface StayInput {
  key: string;
  callId: string;
  vessel: string;
  berth: string;
  arrival: number;
  stayMinutes: number;
  transitMinutes: number;
  proposed: boolean;
}

/** A stretch of the time axis, in percent of the visible period. */
export interface Extent {
  left: number;
  width: number;
}

export interface StayMark extends StayInput {
  top: number;
  height: number;
  bar: Extent;
  inbound: Extent;
  outbound: Extent;
  labelSide: 'left' | 'right';
  labelWidth: number;
}

export interface Row {
  marks: StayMark[];
  height: number;
}

export function extentOf(from: number, start: number, end: number): Extent {
  const percent = (moment: number) => Math.min(100, Math.max(0, ((moment - from) / PERIOD) * 100));
  return { left: percent(start), width: percent(end) - percent(start) };
}

/** A generous guess at the width of a name in the note size, so that neighbours never touch. */
export function labelPixels(text: string): number {
  return Array.from(text).reduce((width, letter) => {
    if (/[ilI.,'|!:;\- ]/.test(letter)) {
      return width + 6;
    }

    if (/[MWm@%]/.test(letter)) {
      return width + 13.5;
    }

    if (/[A-Z]/.test(letter)) {
      return width + 11;
    }

    return width + (letter.charCodeAt(0) > 126 ? 14 : 9);
  }, GAP);
}

function measure(stay: StayInput, from: number) {
  const departure = stay.arrival + stay.stayMinutes * MINUTE;
  const transit = stay.transitMinutes * MINUTE;
  const bar = extentOf(from, stay.arrival, departure);
  const inbound = extentOf(from, stay.arrival - transit, stay.arrival);
  const outbound = extentOf(from, departure, departure + transit);
  const pixels = (percent: number) => (percent / 100) * CHART_MIN_WIDTH;

  const wanted = labelPixels(stay.vessel);
  const labelWidth = Math.min(wanted, LABEL_WIDEST);
  // A longer name wraps; one line more than the guess allows for where the words break.
  const lines = wanted > LABEL_WIDEST ? Math.ceil(wanted / LABEL_WIDEST) + 1 : 1;
  const labelSide = pixels(bar.left) + labelWidth <= CHART_MIN_WIDTH ? ('left' as const) : ('right' as const);
  const labelStart = labelSide === 'left' ? pixels(bar.left) : pixels(bar.left + bar.width) - labelWidth;

  return {
    ...stay,
    bar,
    inbound,
    outbound,
    labelSide,
    labelWidth,
    height: lines * LABEL_LINE + BAR_ROOM,
    start: Math.min(labelStart, pixels(inbound.left)),
    end: Math.max(labelStart + labelWidth, pixels(outbound.left + outbound.width)),
  };
}

/** Puts the stays of one berth into as few lanes as keep their bars and names apart. */
export function layoutRow(stays: readonly StayInput[], from: number): Row {
  const lanes: { end: number; height: number }[] = [];
  const placed = stays
    .map((stay) => measure(stay, from))
    .sort((one, other) => one.start - other.start)
    .map(({ start, end, ...mark }) => {
      let index = lanes.findIndex((lane) => lane.end + GAP <= start);
      index = index < 0 ? lanes.length : index;
      lanes[index] = { end, height: Math.max(lanes[index]?.height ?? 0, mark.height) };
      return { mark, lane: index };
    });

  const tops = lanes.map((_, index) => lanes.slice(0, index).reduce((sum, lane) => sum + lane.height, 0));
  return {
    marks: placed.map(({ mark, lane }) => ({ ...mark, top: tops[lane] ?? 0 })),
    height: lanes.reduce((sum, lane) => sum + lane.height, 0) || LABEL_LINE + BAR_ROOM,
  };
}
