import type { TimeSpan } from '../harbour/tide';

export interface ChartStay {
  callId: string;
  vessel: string;
  berth: string;
  arrival: number;
  departure: number;
  transit: number;
  kind: 'planned' | 'proposed';
}

export interface ChartScale {
  period: TimeSpan;
  width: number;
}

export interface Label {
  place: 'inside' | 'after' | 'before' | 'below';
  /** Left edge and width, counted in pixels from the left edge of the bar. */
  left: number;
  width: number;
  /** The lanes the name takes for itself. */
  lanes: number;
}

export interface PlacedStay {
  stay: ChartStay;
  left: number;
  width: number;
  /** The time alongside, between the two transits, counted from the left edge of the bar. */
  alongside: { left: number; width: number };
  lane: number;
  label: Label;
}

export interface RowLayout {
  stays: PlacedStay[];
  lanes: number;
}

const NARROWEST_BAR = 12;
const LABEL_PADDING = 8;
const GAP = 6;

type Draft = Omit<PlacedStay, 'lane'>;

export function positionOf(time: number, { period, width }: ChartScale): number {
  const share = (time - period.from) / (period.to - period.from);
  return Math.min(Math.max(share, 0), 1) * width;
}

export function isInView(stay: ChartStay, period: TimeSpan): boolean {
  return stay.arrival - stay.transit < period.to && stay.departure + stay.transit > period.from;
}

function placeLabel(bar: { left: number; width: number }, alongside: { left: number; width: number }, text: number, chart: number): Label {
  if (alongside.width >= text) {
    return { place: 'inside', ...alongside, lanes: 0 };
  }
  if (bar.left + bar.width + GAP + text <= chart) {
    return { place: 'after', left: bar.width + GAP, width: text, lanes: 0 };
  }
  if (bar.left - GAP - text >= 0) {
    return { place: 'before', left: -GAP - text, width: text, lanes: 0 };
  }
  const width = Math.min(text, chart);
  // One lane more than the words fill, because lines break unevenly.
  return { place: 'below', left: Math.min(0, chart - width - bar.left), width, lanes: Math.ceil(text / chart) + 1 };
}

function draw(stay: ChartStay, scale: ChartScale, measure: (text: string) => number): Draft {
  const from = positionOf(stay.arrival - stay.transit, scale);
  const to = positionOf(stay.departure + stay.transit, scale);
  const width = Math.max(to - from, NARROWEST_BAR);
  const left = Math.min(from, scale.width - width);
  const arrival = positionOf(stay.arrival, scale);
  const alongside = { left: arrival - left, width: positionOf(stay.departure, scale) - arrival };
  const text = Math.ceil(measure(stay.vessel)) + 2 * LABEL_PADDING;
  return { stay, left, width, alongside, label: placeLabel({ left, width }, alongside, text, scale.width) };
}

function extentOf({ left, width, label }: Draft): { from: number; to: number } {
  return { from: Math.min(left, left + label.left), to: Math.max(left + width, left + label.left + label.width) };
}

/** Puts every bar with its name on the first line of the row where it touches nothing else. */
export function layoutRow(stays: readonly ChartStay[], scale: ChartScale, measure: (text: string) => number): RowLayout {
  const drafts = stays
    .filter((stay) => isInView(stay, scale.period))
    .map((stay) => draw(stay, scale, measure))
    .sort((one, other) => extentOf(one).from - extentOf(other).from);
  const laneEnds: number[] = [];
  const placed = drafts.map((draft) => {
    const extent = extentOf(draft);
    if (draft.label.lanes > 0) {
      const lane = laneEnds.length;
      laneEnds.push(...Array.from({ length: 1 + draft.label.lanes }, () => scale.width));
      return { ...draft, lane };
    }
    const free = laneEnds.findIndex((end) => end + GAP <= extent.from);
    const lane = free < 0 ? laneEnds.length : free;
    laneEnds[lane] = extent.to;
    return { ...draft, lane };
  });
  return { stays: placed, lanes: laneEnds.length };
}
