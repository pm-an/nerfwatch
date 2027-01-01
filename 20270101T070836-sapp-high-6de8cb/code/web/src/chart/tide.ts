import type { Rules, TidePoint } from '../api/client';
import { MINUTE, type Period } from '../shared/time';

const STEP = 5 * MINUTE;

interface Point {
  at: number;
  height: number;
}

const toPoints = (tides: readonly TidePoint[]): Point[] =>
  tides.map((tide) => ({ at: Date.parse(tide.at), height: tide.height })).sort((first, second) => first.at - second.at);

/** The rules in force at a moment; before the first version, the first one. */
export function rulesAt(rules: readonly Rules[], time: number): Rules | undefined {
  return rules.findLast((version) => Date.parse(version.validFrom) <= time) ?? rules[0];
}

function heightAt(points: readonly Point[], time: number): number | undefined {
  const next = points.findIndex((point) => point.at >= time);
  const after = points[next];
  if (!after) {
    return undefined;
  }
  const before = points[next - 1];
  if (!before) {
    return after.at === time ? after.height : undefined;
  }
  const part = (time - before.at) / (after.at - before.at);
  const height = (before.height + after.height) / 2 + ((before.height - after.height) / 2) * Math.cos(Math.PI * part);
  return Math.round(height * 1000) / 1000;
}

function samples(period: Period): number[] {
  const count = Math.floor((period.to - period.from) / STEP) + 1;
  return Array.from({ length: count }, (_, index) => period.from + index * STEP);
}

/** The height every five minutes of the period, where the tide is known. */
export function tideCurve(tides: readonly TidePoint[], period: Period): Point[] {
  const points = toPoints(tides);
  return samples(period).flatMap((at) => {
    const height = heightAt(points, at);
    return height === undefined ? [] : [{ at, height }];
  });
}

export function highWaters(tides: readonly TidePoint[]): Point[] {
  const points = toPoints(tides);
  return points.filter((point, index) => {
    const neighbours = [points[index - 1], points[index + 1]].filter((other) => other !== undefined);
    return neighbours.length > 0 && neighbours.every((other) => other.height < point.height);
  });
}

/** When the channel is deep enough for a ship of this draught for long enough to pass it. */
export function waterWindows(
  tides: readonly TidePoint[],
  rules: readonly Rules[],
  draught: number,
  period: Period,
): Period[] {
  const windows: Period[] = [];
  let open: Period | undefined;
  for (const { at, height } of tideCurve(tides, period)) {
    const inForce = rulesAt(rules, at);
    if (!inForce || inForce.channelDepth + height - inForce.underKeelClearance < draught - 1e-9) {
      open = undefined;
    } else if (open && at - open.to === STEP) {
      open.to = at;
    } else {
      open = { from: at, to: at };
      windows.push(open);
    }
  }
  return windows.filter((window) => {
    const transit = (rulesAt(rules, window.from)?.transitMinutes ?? 0) * MINUTE;
    return window.to - window.from >= transit || window.from === period.from || window.to === period.to;
  });
}
