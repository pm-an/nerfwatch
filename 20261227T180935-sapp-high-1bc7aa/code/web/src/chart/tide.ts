import type { RulesResponse, TidePoint } from '../api/schema';
import type { Period } from '../board/period';
import { minute } from '../shared/time';

const step = 5 * minute;

/** Tide height in metres, rounded to millimetres, or null where the points do not reach. */
export function tideHeight(tides: TidePoint[], time: number): number | null {
  const after = tides.findIndex((point) => Date.parse(point.at) >= time);
  const next = tides[after];
  if (!next) {
    return null;
  }
  const nextTime = Date.parse(next.at);
  if (nextTime === time) {
    return next.height;
  }
  const previous = tides[after - 1];
  if (!previous) {
    return null;
  }
  const previousTime = Date.parse(previous.at);
  const share = (time - previousTime) / (nextTime - previousTime);
  const height = (previous.height + next.height) / 2 + ((previous.height - next.height) / 2) * Math.cos(Math.PI * share);
  return Math.round(height * 1000) / 1000;
}

export interface TideSample {
  time: number;
  height: number;
}

export function sampleTide(tides: TidePoint[], period: Period): TideSample[] {
  const samples: TideSample[] = [];
  for (let time = period.from; time <= period.to; time += step) {
    const height = tideHeight(tides, time);
    if (height !== null) {
      samples.push({ time, height });
    }
  }
  return samples;
}

/** The first high water from a moment on. */
export function nextHighWater(tides: TidePoint[], from: number): TidePoint | undefined {
  return tides.find((point, index) => {
    const neighbours = [tides[index - 1], tides[index + 1]].filter((other) => other !== undefined);
    return Date.parse(point.at) >= from && neighbours.length > 0 && neighbours.every((other) => other.height < point.height);
  });
}

export function rulesAt(rules: RulesResponse[], time: number): RulesResponse | undefined {
  return rules.findLast((version) => Date.parse(version.validFrom) <= time) ?? rules[0];
}

export function transitLength(rules: RulesResponse[], arrival: number): number {
  return (rulesAt(rules, arrival)?.transitMinutes ?? 0) * minute;
}

/** The tide a ship of this draught needs to pass the channel. */
export function neededTide(rules: RulesResponse[], draught: number, time: number): number {
  const version = rulesAt(rules, time);
  return version ? draught + version.underKeelClearance - version.channelDepth : Infinity;
}

/** The parts of the period in which the channel is deep enough for the draught. */
export function passableWindows(samples: TideSample[], rules: RulesResponse[], draught: number): Period[] {
  const windows: Period[] = [];
  let open: Period | null = null;
  for (const { time, height } of samples) {
    if (height < neededTide(rules, draught, time)) {
      open = null;
    } else if (open) {
      open.to = time;
    } else {
      open = { from: time, to: time };
      windows.push(open);
    }
  }
  return windows.filter((window) => window.to > window.from);
}
