import { minute } from '../shared/time';
import type { Span } from './tide';

export interface ChartStay {
  key: string;
  callId: string;
  vessel: string;
  berth: string;
  arrival: number;
  stayMinutes: number;
  transit: number;
  isProposed: boolean;
}

export interface Scale {
  period: Span;
  width: number;
}

interface Extent {
  left: number;
  width: number;
}

export interface Bar {
  stay: ChartStay;
  lane: number;
  /** The whole bar with its transits and its name. */
  box: Extent;
  /** The parts inside the box. */
  visit: Extent;
  hull: Extent;
  name: { left: number; isInside: boolean };
}

export interface BerthLayout {
  laneCount: number;
  bars: Bar[];
}

const nameGap = 6;
const hullPadding = 12;
const laneGap = 10;

export const visitOf = (stay: ChartStay): Span => ({
  from: stay.arrival - stay.transit,
  to: stay.arrival + stay.stayMinutes * minute + stay.transit,
});

export const overlaps = (a: Span, b: Span): boolean => a.from < b.to && b.from < a.to;

export const positionOf = ({ period, width }: Scale, time: number): number => ((time - period.from) / (period.to - period.from)) * width;

export function extentOf(scale: Scale, span: Span): Extent {
  const left = Math.min(Math.max(positionOf(scale, span.from), 0), scale.width);
  const right = Math.min(Math.max(positionOf(scale, span.to), 0), scale.width);
  return { left, width: right - left };
}

/** The name goes in the hull when it fits there, else behind the ship, else before it. */
function placeName(visit: Extent, hull: Extent, nameWidth: number, chartWidth: number): Bar['name'] {
  if (nameWidth + 2 * hullPadding <= hull.width) {
    return { left: hull.left + hullPadding, isInside: true };
  }
  const behind = visit.left + visit.width + nameGap;
  const before = visit.left - nameGap - nameWidth;
  return { left: behind + nameWidth > chartWidth && before >= 0 ? before : behind, isInside: false };
}

function toBar(stay: ChartStay, scale: Scale, nameWidth: number): Bar {
  const visit = extentOf(scale, visitOf(stay));
  const hull = extentOf(scale, { from: stay.arrival, to: stay.arrival + stay.stayMinutes * minute });
  const name = placeName(visit, hull, nameWidth, scale.width);
  const left = Math.min(visit.left, name.left);
  const right = Math.max(visit.left + visit.width, name.left + nameWidth);
  return {
    stay,
    lane: 0,
    box: { left, width: right - left },
    visit: { left: visit.left - left, width: visit.width },
    hull: { left: hull.left - left, width: hull.width },
    name: { ...name, left: name.left - left },
  };
}

/** Puts the stays of one berth in as few lanes as needed for no bar or name to touch another. */
export function layOutBerth(stays: readonly ChartStay[], scale: Scale, widthOf: (name: string) => number): BerthLayout {
  const laneEnds: number[] = [];
  const bars = stays
    .filter((stay) => overlaps(visitOf(stay), scale.period))
    .map((stay) => toBar(stay, scale, widthOf(stay.vessel)))
    .toSorted((a, b) => a.box.left - b.box.left)
    .map((bar) => {
      const free = laneEnds.findIndex((end) => end + laneGap <= bar.box.left);
      const lane = free === -1 ? laneEnds.length : free;
      laneEnds[lane] = bar.box.left + bar.box.width;
      return { ...bar, lane };
    });
  return { laneCount: Math.max(laneEnds.length, 1), bars };
}
