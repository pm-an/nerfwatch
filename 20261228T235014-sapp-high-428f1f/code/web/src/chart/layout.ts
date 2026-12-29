import type { Period } from '../time/time';

/** A ship at a berth, planned or proposed, with the transits before and after its stay. */
export interface ChartStay {
  callId: string;
  vesselName: string;
  berth: string;
  arrival: number;
  departure: number;
  transit: number;
  isProposed: boolean;
}

export interface Span {
  left: number;
  width: number;
}

/** A stay with the place of its box in a lane. The spans of the parts count from the left of the box. */
export interface PlacedStay {
  stay: ChartStay;
  box: Span;
  gapBefore: number;
  hull: Span;
  transits: Span[];
}

/** How wide the chart is, and how wide a name gets on it. */
export interface Scale {
  width: number;
  widthOf: (text: string) => number;
}

const LANE_GAP = 6;
const LABEL_INSET = 4;
const WIDEST_NAME = 400;

export function xAt(time: number, period: Period, width: number): number {
  const inside = Math.min(Math.max(time, period.from), period.to);
  return ((inside - period.from) / (period.to - period.from)) * width;
}

export function spanOf(part: Period, period: Period, width: number): Span {
  const left = xAt(part.from, period, width);
  return { left, width: xAt(part.to, period, width) - left };
}

export function visitOf(stay: ChartStay): Period {
  return { from: stay.arrival - stay.transit, to: stay.departure + stay.transit };
}

export function overlaps(one: Period, other: Period): boolean {
  return one.from < other.to && other.from < one.to;
}

function boxOf(stay: ChartStay, period: Period, scale: Scale): Span {
  const visit = spanOf(visitOf(stay), period, scale.width);
  const nameWidth = Math.min(scale.widthOf(stay.vesselName), WIDEST_NAME, scale.width);
  const left = Math.min(visit.left, scale.width - nameWidth);
  return { left, width: Math.max(visit.left + visit.width, left + nameWidth) - left };
}

/**
 * Puts the stays of one berth in lanes. A box holds a ship and its whole name, so ships whose names would run into each
 * other end up below one another.
 */
export function toLanes(stays: ChartStay[], period: Period, scale: Scale): PlacedStay[][] {
  const lanes: { placed: PlacedStay[]; end: number }[] = [];
  const inView = stays.filter((stay) => overlaps(visitOf(stay), period)).sort((one, other) => one.arrival - other.arrival);
  for (const stay of inView) {
    const box = boxOf(stay, period, scale);
    let lane = lanes.find((candidate) => candidate.end + LANE_GAP <= box.left);
    if (!lane) {
      lane = { placed: [], end: 0 };
      lanes.push(lane);
    }
    const fromBox = (part: Period) => {
      const span = spanOf(part, period, scale.width);
      return { left: span.left - box.left, width: span.width };
    };
    lane.placed.push({
      stay,
      box,
      gapBefore: box.left - lane.end,
      hull: fromBox({ from: stay.arrival, to: stay.departure }),
      transits: [
        fromBox({ from: stay.arrival - stay.transit, to: stay.arrival }),
        fromBox({ from: stay.departure, to: stay.departure + stay.transit }),
      ],
    });
    lane.end = box.left + box.width;
  }
  return lanes.map((lane) => lane.placed);
}

/** Keeps the labels that have room, from left to right. Each is centred on its place but stays inside the chart. */
export function placeLabels<T extends { x: number; text: string }>(labels: T[], scale: Scale): (T & { left: number })[] {
  let end = LABEL_INSET;
  return labels.flatMap((label) => {
    const width = scale.widthOf(label.text);
    const left = Math.min(Math.max(label.x - width / 2, LABEL_INSET), scale.width - width);
    if (left < end) {
      return [];
    }
    end = left + width;
    return [{ ...label, left }];
  });
}
