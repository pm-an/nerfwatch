import type { Period } from '../harbour/period';
import { overlaps, type Stay } from '../harbour/stays';
import { HOUR } from '../shared/time';

/** Lengths on the chart, in rem. */
export const chart = { minWidth: 54, tideHeight: 10, axisHeight: 2.75, minRowHeight: 7, laneHeight: 3, rowPadding: 0.75, gap: 0.75 };

export interface Bar {
  stay: Stay;
  lane: number;
  /** The box around the drawing and the name, in rem from the start of the chart. */
  left: number;
  width: number;
  /** Parts of the drawing, in rem from the left of the box. */
  ship: Part;
  wayIn: Part;
  wayOut: Part;
}

export interface Part {
  left: number;
  width: number;
}

export interface Scale {
  width: number;
  at: (time: number) => number;
}

export function createScale(period: Period, width: number): Scale {
  return {
    width,
    at: (time) => (Math.min(Math.max(time - period.from, 0), period.to - period.from) / (period.to - period.from)) * width,
  };
}

const NAME_SIZE = 0.8125;

function characterWidth(character: string): number {
  if (/[a-z0-9 .,'-]/.test(character)) {
    return /[mw]/.test(character) ? 1 : 0.66;
  }
  if (/[A-Z]/.test(character)) {
    return /[MW]/.test(character) ? 1.05 : 0.82;
  }
  return character < '\u2000' ? 1 : 1.6;
}

/** A width in rem that a name does not exceed in any usual sans-serif font. */
export function nameWidth(name: string): number {
  return Array.from(name).reduce((sum, character) => sum + characterWidth(character), 0) * NAME_SIZE;
}

function drawBar(stay: Stay, scale: Scale): Omit<Bar, 'lane'> {
  const start = scale.at(stay.arrival - stay.transit);
  const arrival = scale.at(stay.arrival);
  const departure = scale.at(stay.departure);
  const end = scale.at(stay.departure + stay.transit);
  const text = Math.min(nameWidth(stay.vessel), scale.width);
  const left = Math.min(start, scale.width - text);
  return {
    stay,
    left,
    width: Math.max(end - left, text),
    ship: { left: arrival - left, width: departure - arrival },
    wayIn: { left: start - left, width: arrival - start },
    wayOut: { left: departure - left, width: end - departure },
  };
}

/** Puts the stays at one berth in as few lanes as needed to keep names and drawings apart. */
export function layOutBars(stays: Stay[], period: Period, scale: Scale): Bar[] {
  const laneEnds: number[] = [];
  return stays
    .filter((stay) => overlaps(stay, period))
    .map((stay) => drawBar(stay, scale))
    .sort((one, other) => one.left - other.left || one.stay.arrival - other.stay.arrival)
    .map((bar) => {
      const free = laneEnds.findIndex((end) => end + chart.gap <= bar.left);
      const lane = free === -1 ? laneEnds.length : free;
      laneEnds[lane] = bar.left + bar.width;
      return { ...bar, lane };
    });
}

export function rowHeight(bars: Bar[]): number {
  const lanes = Math.max(0, ...bars.map((bar) => bar.lane + 1));
  return Math.max(chart.minRowHeight, lanes * chart.laneHeight + chart.rowPadding);
}

export function axisTimes(period: Period): number[] {
  const times: number[] = [];
  for (let time = Math.ceil(period.from / (6 * HOUR)) * 6 * HOUR; time < period.to; time += 6 * HOUR) {
    times.push(time);
  }
  return times;
}
