import type { RulesResponse, TidePoint } from '../api/schema';
import { MINUTE, type Period } from '../shared/time';

const SAMPLE_EVERY = 5 * MINUTE;

export interface TideMark {
  at: number;
  height: number;
  isHigh: boolean;
}

/** The tide between two known points follows a cosine. Outside the points it is unknown. */
export function tideHeight(tides: TidePoint[], time: number): number | undefined {
  const next = tides.findIndex((point) => Date.parse(point.at) >= time);
  const after = tides[next];
  if (after === undefined) {
    return undefined;
  }
  if (Date.parse(after.at) === time) {
    return after.height;
  }
  const before = tides[next - 1];
  if (before === undefined) {
    return undefined;
  }
  const start = Date.parse(before.at);
  const progress = (time - start) / (Date.parse(after.at) - start);
  const height = (before.height + after.height) / 2 + ((before.height - after.height) / 2) * Math.cos(Math.PI * progress);
  return Math.round(height * 1000) / 1000;
}

/** The heights in a period at even distances, without the moments at which the tide is unknown. */
export function sampleTide(tides: TidePoint[], period: Period, every = SAMPLE_EVERY) {
  const samples: { at: number; height: number }[] = [];
  for (let at = period.from; at <= period.to; at += every) {
    const height = tideHeight(tides, at);
    if (height !== undefined) {
      samples.push({ at, height });
    }
  }
  return samples;
}

export function tideMarks(tides: TidePoint[]): TideMark[] {
  return tides.map((point, index) => {
    const neighbour = tides[index - 1] ?? tides[index + 1];
    return { at: Date.parse(point.at), height: point.height, isHigh: neighbour === undefined || point.height > neighbour.height };
  });
}

export const nextHighWater = (tides: TidePoint[], after: number) =>
  tideMarks(tides).find((mark) => mark.isHigh && mark.at >= after);

/** The parts of a period in which the channel is deep enough for a ship. */
export function passableWater(tides: TidePoint[], rules: RulesResponse[], draught: number, period: Period): Period[] {
  const windows: Period[] = [];
  for (const { at, height } of sampleTide(tides, period)) {
    const inForce = rules.findLast((version) => Date.parse(version.validFrom) <= at) ?? rules[0];
    if (inForce === undefined || inForce.channelDepth + height < draught + inForce.underKeelClearance) {
      continue;
    }
    const last = windows.at(-1);
    if (last?.to === at) {
      last.to = Math.min(at + SAMPLE_EVERY, period.to);
    } else if (at < period.to) {
      windows.push({ from: at, to: Math.min(at + SAMPLE_EVERY, period.to) });
    }
  }
  return windows;
}
