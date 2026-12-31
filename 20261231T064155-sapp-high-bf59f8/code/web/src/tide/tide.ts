import type { Rules, TidePoint } from '../api/client';
import { MINUTE } from '../shared/time';

export interface Interval {
  from: number;
  to: number;
}

const SAMPLE = 5 * MINUTE;

/** The height at a moment, on a cosine between the two neighbouring tide points, or null outside them. */
export function heightAt(tides: readonly TidePoint[], moment: number): number | null {
  const next = tides.findIndex((point) => Date.parse(point.at) >= moment);
  const after = tides[next];
  if (!after) {
    return null;
  }

  if (Date.parse(after.at) === moment) {
    return after.height;
  }

  const before = tides[next - 1];
  if (!before) {
    return null;
  }

  const phase = (moment - Date.parse(before.at)) / (Date.parse(after.at) - Date.parse(before.at));
  const height = (before.height + after.height) / 2 + ((before.height - after.height) / 2) * Math.cos(Math.PI * phase);
  return Math.round(height * 1000) / 1000;
}

export function nextHighWater(tides: readonly TidePoint[], moment: number): TidePoint | undefined {
  return tides.find((point, index) => Date.parse(point.at) >= moment && isHighWater(tides, index));
}

export function isHighWater(tides: readonly TidePoint[], index: number): boolean {
  const height = tides[index]?.height ?? Number.NEGATIVE_INFINITY;
  return [tides[index - 1], tides[index + 1]].every((neighbour) => !neighbour || neighbour.height < height);
}

/** The rule version that has started last, or the first one before any has. */
export function rulesAt(rules: readonly Rules[], moment: number): Rules | undefined {
  return rules.findLast((version) => Date.parse(version.validFrom) <= moment) ?? rules[0];
}

/** The height of tide the channel needs before a ship of this draught may pass. */
export const tideNeeded = (draught: number, rules: Rules) =>
  Math.round((draught + rules.underKeelClearance - rules.channelDepth) * 1000) / 1000;

/** The stretches of a period in which the channel is deep enough for the draught. */
export function passableWindows(
  tides: readonly TidePoint[],
  rules: readonly Rules[],
  draught: number,
  period: Interval,
): Interval[] {
  const windows: Interval[] = [];
  let open: number | null = null;
  for (let moment = period.from; moment <= period.to; moment += SAMPLE) {
    const height = heightAt(tides, moment);
    const version = rulesAt(rules, moment);
    const passable = height !== null && version !== undefined && height >= tideNeeded(draught, version);
    if (passable) {
      open ??= moment;
    }

    if (open !== null && (!passable || moment + SAMPLE > period.to)) {
      windows.push({ from: open, to: passable ? moment : moment - SAMPLE });
      open = null;
    }
  }

  return windows;
}
