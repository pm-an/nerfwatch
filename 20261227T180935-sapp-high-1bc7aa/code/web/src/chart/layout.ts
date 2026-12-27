import type { Period } from '../board/period';

export interface Stay {
  id: string;
  vessel: string;
  berth: string;
  arrival: number;
  departure: number;
  transit: number;
  isProposal: boolean;
}

export interface Span {
  left: number;
  width: number;
}

export type LabelSide = 'inside' | 'left' | 'right';

export interface PlacedStay {
  stay: Stay;
  lane: number;
  bar: Span;
  inbound: Span;
  alongside: Span;
  outbound: Span;
  label: LabelSide;
}

/** Room around a name, including the pointed bow of the bar. */
const labelPadding = 28;
const gapBetweenStays = 6;
const narrowestTimeline = 768;

export function spanOf(period: Period, width: number, from: number, to: number): Span {
  const scale = width / (period.to - period.from);
  const left = Math.max(0, from - period.from) * scale;
  const right = Math.min(period.to - period.from, to - period.from) * scale;
  return { left, width: Math.max(0, right - left) };
}

function place(stay: Stay, period: Period, width: number, labelWidth: number) {
  const bar = spanOf(period, width, stay.arrival - stay.transit, stay.departure + stay.transit);
  const alongside = spanOf(period, width, stay.arrival, stay.departure);
  const room = labelWidth + labelPadding;
  const right = bar.left + bar.width;
  const label: LabelSide = alongside.width >= room ? 'inside' : right + room <= width ? 'right' : 'left';
  return {
    stay,
    bar,
    alongside,
    inbound: spanOf(period, width, stay.arrival - stay.transit, stay.arrival),
    outbound: spanOf(period, width, stay.departure, stay.departure + stay.transit),
    label,
    start: label === 'left' ? bar.left - room : bar.left,
    end: label === 'right' ? right + room : right,
  };
}

/** The room there is, or more when a name would fit neither in its bar nor beside it. */
export function timelineWidth(available: number, stays: Stay[], period: Period, measure: (text: string) => number): number {
  const width = Math.max(available, narrowestTimeline);
  const allFit = stays.every((stay) => place(stay, period, width, measure(stay.vessel)).start >= 0);
  return allFit ? width : Math.max(width, 3 * Math.max(...stays.map((stay) => measure(stay.vessel) + labelPadding)));
}

/** Places the stays of one berth. Bars and names that would touch each other get lanes of their own. */
export function placeStays(stays: Stay[], period: Period, width: number, measure: (text: string) => number): PlacedStay[] {
  const laneEnds: number[] = [];
  return stays
    .filter((stay) => stay.departure + stay.transit > period.from && stay.arrival - stay.transit < period.to)
    .map((stay) => place(stay, period, width, measure(stay.vessel)))
    .sort((one, other) => one.start - other.start)
    .map(({ start, end, ...placed }) => {
      const free = laneEnds.findIndex((laneEnd) => laneEnd + gapBetweenStays <= start);
      const lane = free === -1 ? laneEnds.length : free;
      laneEnds[lane] = end;
      return { ...placed, lane };
    });
}

export function laneCount(stays: PlacedStay[]): number {
  return Math.max(1, ...stays.map((placed) => placed.lane + 1));
}
