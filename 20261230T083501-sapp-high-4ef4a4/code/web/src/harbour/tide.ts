import type { Call, Rules, TidePoint } from '../api/client';
import { MINUTE } from '../shared/time';
import type { Period } from './period';

const STEP = 5 * MINUTE;

export function heightAt(tides: TidePoint[], time: number): number | null {
  const index = tides.findIndex((point) => Date.parse(point.at) >= time);
  const next = tides[index];
  if (!next) {
    return null;
  }
  const end = Date.parse(next.at);
  if (end === time) {
    return next.height;
  }
  const previous = tides[index - 1];
  if (!previous) {
    return null;
  }
  const start = Date.parse(previous.at);
  const passed = (time - start) / (end - start);
  const height = (previous.height + next.height) / 2 + ((previous.height - next.height) / 2) * Math.cos(Math.PI * passed);
  return Math.round(height * 1000) / 1000;
}

export interface TideSample {
  time: number;
  height: number;
}

export function sampleTide(tides: TidePoint[], period: Period): TideSample[] {
  const samples: TideSample[] = [];
  for (let time = period.from; time <= period.to; time = time < period.to ? Math.min(time + 3 * STEP, period.to) : time + STEP) {
    const height = heightAt(tides, time);
    if (height !== null) {
      samples.push({ time, height });
    }
  }
  return samples;
}

export function isHighWater(tides: TidePoint[], index: number): boolean {
  const height = tides[index]?.height ?? 0;
  const neighbours = [tides[index - 1], tides[index + 1]].filter((point) => point !== undefined);
  return neighbours.length > 0 && neighbours.every((point) => point.height < height);
}

/** The first high water from now on, or from the start of the period when that is still to come or long past. */
export function nextHighWater(tides: TidePoint[], period: Period, now: number): TidePoint | undefined {
  const start = now > period.from && now < period.to ? now : period.from;
  return tides.find((point, index) => Date.parse(point.at) >= start && isHighWater(tides, index));
}

export function rulesAt(rules: Rules[], time: number): Rules | undefined {
  return rules.findLast((version) => Date.parse(version.validFrom) <= time) ?? rules[0];
}

/** The tide that a ship needs to pass the channel. */
export function neededTide(call: Call, rules: Rules): number {
  return call.draught + rules.underKeelClearance - rules.channelDepth;
}

/** The stretches of a period in which the channel is deep enough for a ship. */
export function movableWindows(call: Call, tides: TidePoint[], rules: Rules[], period: Period): Period[] {
  const windows: Period[] = [];
  let open: Period | null = null;
  for (let time = period.from; time <= period.to; time += STEP) {
    const height = heightAt(tides, time);
    const version = rulesAt(rules, time);
    if (height === null || !version || height < neededTide(call, version)) {
      open = null;
    } else if (open) {
      open.to = time;
    } else {
      open = { from: time, to: time };
      windows.push(open);
    }
  }
  return windows;
}
