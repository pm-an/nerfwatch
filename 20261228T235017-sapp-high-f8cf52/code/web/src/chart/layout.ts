import { PERIOD } from '../time';

/** The narrowest the time axis gets, in pixels. Narrower screens scroll it. */
export const PLOT_WIDTH = 1344;
const GAP = 6;

export interface Stay {
  key: string;
  callId: string;
  vessel: string;
  berth: string;
  arrival: number;
  departure: number;
  transit: number;
  kind: 'planned' | 'preview';
}

/** Where a stay is drawn. All numbers are percentages: of the plot for the box, of the box for its parts. */
export interface Bar extends Stay {
  lane: number;
  left: number;
  width: number;
  alignRight: boolean;
  inbound: { left: number; width: number };
  body: { left: number; width: number };
  outbound: { left: number; width: number };
}

// Generous on purpose: a name must never be wider than the room kept for it.
function nameWidth(name: string): number {
  return Array.from(name).reduce((width, letter) => {
    if (/[MWm@%]/.test(letter)) return width + 13.5;
    if (/[A-Zw&#]/.test(letter)) return width + 11;
    return width + (/[ -~]/.test(letter) ? 8.5 : 16);
  }, 8);
}

export const overlapsPeriod = (stay: Stay, from: number) =>
  stay.arrival - stay.transit < from + PERIOD && stay.departure + stay.transit > from;

function place(stay: Stay, from: number) {
  const x = (time: number) => Math.min(Math.max(((time - from) / PERIOD) * PLOT_WIDTH, 0), PLOT_WIDTH);
  const start = x(stay.arrival - stay.transit);
  const end = x(stay.departure + stay.transit);
  const name = nameWidth(stay.vessel);
  // A name that would run off the plot ends at its edge instead of starting at the bar.
  const alignRight = start + name > PLOT_WIDTH;
  const left = alignRight ? Math.max(PLOT_WIDTH - name, 0) : start;
  const right = alignRight ? PLOT_WIDTH : Math.max(end, start + name);
  const part = (begin: number, stop: number) => ({
    left: ((x(begin) - left) / (right - left)) * 100,
    width: ((x(stop) - x(begin)) / (right - left)) * 100,
  });
  return {
    pixels: { left, right },
    bar: {
      ...stay,
      left: (left / PLOT_WIDTH) * 100,
      width: ((right - left) / PLOT_WIDTH) * 100,
      alignRight,
      inbound: part(stay.arrival - stay.transit, stay.arrival),
      body: part(stay.arrival, stay.departure),
      outbound: part(stay.departure, stay.departure + stay.transit),
    },
  };
}

/** Stacks the stays of one berth in lanes so that no bar or name covers another. */
export function layoutStays(stays: readonly Stay[], from: number): { bars: Bar[]; lanes: number } {
  const ends: number[] = [];
  const bars = stays
    .filter((stay) => overlapsPeriod(stay, from))
    .map((stay) => place(stay, from))
    .sort((left, right) => left.pixels.left - right.pixels.left)
    .map(({ pixels, bar }) => {
      const free = ends.findIndex((end) => end + GAP <= pixels.left);
      const lane = free < 0 ? ends.length : free;
      ends[lane] = pixels.right;
      return { ...bar, lane };
    });
  return { bars, lanes: ends.length };
}
