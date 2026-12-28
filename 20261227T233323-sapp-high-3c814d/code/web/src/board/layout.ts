import type { Span } from '../harbour/tide';

export type StayKind = 'planned' | 'proposed' | 'suggested';

export interface ChartStay {
  callId: string;
  vessel: string;
  berth: string;
  arrival: number;
  departure: number;
  transit: number;
  kind: StayKind;
}

/** A stretch in per cent of the width it is drawn in. */
export interface Stretch {
  left: number;
  width: number;
}

export interface PlacedStay {
  stay: ChartStay;
  box: Stretch;
  /** Where in the box the visit begins, and with it the name if there is room. */
  offset: number;
  transits: Stretch[];
  berthed: Stretch | undefined;
}

/**
 * The width of the chart, in name characters, at its narrowest. It goes with the `min-w-[80rem]` of the chart,
 * and taking each character as wide as it can be keeps names apart.
 */
const CHART_CHARACTERS = 96;

/** A longer name than this wraps, so that it stays by its bar. */
const LONGEST_LINE = 36;

export const labelShare = (text: string, most = 100) => Math.min(most, ((Array.from(text).length + 2) / CHART_CHARACTERS) * 100);

export const share = (moment: number, period: Span) => ((moment - period.from) / (period.to - period.from)) * 100;

/** The part of a span inside the period, or undefined when none of it is. */
export function clip(span: Span, period: Span): Stretch | undefined {
  const left = Math.max(0, share(span.from, period));
  const right = Math.min(100, share(span.to, period));
  return right > left ? { left, width: right - left } : undefined;
}

/** Room for a label of the given share that starts at the span, pulled left where it would leave the chart. */
export function boxFor(seen: Stretch, label: number): Stretch {
  const left = Math.max(0, Math.min(seen.left, 100 - label));
  const right = Math.min(100, Math.max(seen.left + seen.width, left + label));
  return { left, width: right - left };
}

const within = (part: Stretch, box: Stretch): Stretch => ({
  left: ((part.left - box.left) / box.width) * 100,
  width: (part.width / box.width) * 100,
});

function place(stay: ChartStay, period: Span): PlacedStay | undefined {
  const visit = { from: stay.arrival - stay.transit, to: stay.departure + stay.transit };
  const seen = clip(visit, period);
  if (!seen) {
    return undefined;
  }

  const box = boxFor(seen, labelShare(stay.vessel, (LONGEST_LINE / CHART_CHARACTERS) * 100));
  const berthed = clip({ from: stay.arrival, to: stay.departure }, period);
  const transits = [
    { from: visit.from, to: stay.arrival },
    { from: stay.departure, to: visit.to },
  ];
  return {
    stay,
    box,
    offset: within(seen, box).left,
    transits: transits.flatMap((transit) => {
      const part = clip(transit, period);
      return part ? [within(part, box)] : [];
    }),
    berthed: berthed && within(berthed, box),
  };
}

/** The stays in view, spread over as many lanes as it takes for no two to touch. */
export function toLanes(stays: readonly ChartStay[], period: Span): PlacedStay[][] {
  const placed = stays
    .flatMap((stay) => place(stay, period) ?? [])
    .sort((a, b) => a.box.left - b.box.left || a.stay.arrival - b.stay.arrival);
  const lanes: PlacedStay[][] = [];
  for (const item of placed) {
    const free = lanes.find((lane) => {
      const last = lane.at(-1);
      return last !== undefined && last.box.left + last.box.width < item.box.left;
    });
    if (free) {
      free.push(item);
    } else {
      lanes.push([item]);
    }
  }

  return lanes;
}
