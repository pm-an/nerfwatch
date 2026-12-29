import type { RulesResponse, TidePoint } from '../api/schema';
import { MINUTE, type Period } from '../time/time';

export interface Water {
  at: number;
  height: number;
}

const WINDOW_STEP = 5 * MINUTE;

export function toWaters(points: TidePoint[]): Water[] {
  return points.map((point) => ({ at: Date.parse(point.at), height: point.height }));
}

/** The tide between two neighbouring high and low waters is half a cosine. Null where the points do not reach. */
export function heightAt(waters: Water[], time: number): number | null {
  const next = waters.findIndex((water) => water.at >= time);
  const after = waters[next];
  if (!after) {
    return null;
  }
  if (after.at === time) {
    return after.height;
  }
  const before = waters[next - 1];
  if (!before) {
    return null;
  }
  const progress = (time - before.at) / (after.at - before.at);
  return (before.height + after.height) / 2 + ((before.height - after.height) / 2) * Math.cos(Math.PI * progress);
}

export function isHighWater(waters: Water[], index: number): boolean {
  const height = waters[index]?.height ?? -Infinity;
  return height > (waters[index - 1]?.height ?? -Infinity) && height > (waters[index + 1]?.height ?? -Infinity);
}

export function nextHighWater(waters: Water[], from: number): Water | undefined {
  return waters.find((water, index) => water.at >= from && isHighWater(waters, index));
}

/** The rules in force at a moment. Before the first version starts, that first one counts. */
export function rulesAt(rules: RulesResponse[], time: number): RulesResponse | undefined {
  const versions = [...rules].sort((one, other) => Date.parse(one.validFrom) - Date.parse(other.validFrom));
  return versions.findLast((version) => Date.parse(version.validFrom) <= time) ?? versions[0];
}

/** The tide a ship needs to pass the channel. */
export function neededHeight(rules: RulesResponse, draught: number): number {
  return draught + rules.underKeelClearance - rules.channelDepth;
}

/** The parts of the period in which the channel is deep enough, as long as they last for a whole transit. */
export function passableWindows(waters: Water[], rules: RulesResponse[], draught: number, period: Period): Period[] {
  const windows: Period[] = [];
  let open: number | null = null;
  for (let time = period.from; time <= period.to; time += WINDOW_STEP) {
    const inForce = rulesAt(rules, time);
    const height = heightAt(waters, time);
    const isDeep = time < period.to && inForce !== undefined && height !== null && height >= neededHeight(inForce, draught);
    if (isDeep) {
      open ??= time;
    } else if (open !== null) {
      windows.push({ from: open, to: time });
      open = null;
    }
  }
  return windows.filter((window) => window.to - window.from >= (rulesAt(rules, window.from)?.transitMinutes ?? 0) * MINUTE);
}
