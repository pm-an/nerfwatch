import type { RulesResponse, TidePoint } from '../api/schema';
import { MINUTE } from './time';

export interface Span {
  from: number;
  to: number;
}

export interface Point {
  at: number;
  height: number;
}

export const toPoints = (tides: readonly TidePoint[]): Point[] =>
  tides.map((tide) => ({ at: Date.parse(tide.at), height: tide.height })).sort((a, b) => a.at - b.at);

/** The height of the water, on a cosine between the two neighbouring points. */
export function heightAt(points: readonly Point[], moment: number): number | undefined {
  const next = points.findIndex((point) => point.at >= moment);
  const after = points[next];
  if (!after) {
    return undefined;
  }

  if (after.at === moment) {
    return after.height;
  }

  const before = points[next - 1];
  if (!before) {
    return undefined;
  }

  const share = (moment - before.at) / (after.at - before.at);
  return (before.height + after.height) / 2 + ((before.height - after.height) / 2) * Math.cos(Math.PI * share);
}

export const nextHighWater = (points: readonly Point[], after: number): Point | undefined =>
  points.find(
    (point, index) =>
      point.at >= after &&
      point.height > (points[index - 1]?.height ?? -Infinity) &&
      point.height > (points[index + 1]?.height ?? -Infinity),
  );

export function rulesAt(rules: readonly RulesResponse[], moment: number): RulesResponse | undefined {
  const sorted = [...rules].sort((a, b) => Date.parse(a.validFrom) - Date.parse(b.validFrom));
  return sorted.findLast((version) => Date.parse(version.validFrom) <= moment) ?? sorted[0];
}

/** The height the tide must reach for a ship of this draught to pass the channel. */
export function neededTide(rules: readonly RulesResponse[], moment: number, draught: number): number | undefined {
  const version = rulesAt(rules, moment);
  return version && draught + version.underKeelClearance - version.channelDepth;
}

/** When the channel is deep enough for the ship, looked at every five minutes. */
export function movementWindows(points: readonly Point[], rules: readonly RulesResponse[], draught: number, period: Span): Span[] {
  const windows: Span[] = [];
  let open: number | undefined;
  for (let moment = period.from; moment <= period.to; moment += 5 * MINUTE) {
    const height = heightAt(points, moment);
    const needed = neededTide(rules, moment, draught);
    const passes = height !== undefined && needed !== undefined && Math.round(height * 1000) >= Math.round(needed * 1000);
    if (passes) {
      open ??= moment;
    }

    if (open !== undefined && (!passes || moment + 5 * MINUTE > period.to)) {
      windows.push({ from: open, to: passes ? moment : moment - 5 * MINUTE });
      open = undefined;
    }
  }

  return windows;
}
