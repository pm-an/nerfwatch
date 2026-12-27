import type { Rules, TidePoint } from '../api/harbour';
import { MINUTE } from '../shared/time';

const SAMPLE = 5 * MINUTE;

export interface Span {
  start: number;
  end: number;
}

interface Point {
  at: number;
  height: number;
}

export const toPoints = (tides: readonly TidePoint[]): Point[] =>
  tides.map((tide) => ({ at: Date.parse(tide.at), height: tide.height })).sort((one, other) => one.at - other.at);

/** The rules in force at a moment; the first version also covers anything before it starts. */
export function rulesAt(rules: readonly Rules[], at: number): Rules | undefined {
  return rules.findLast((version) => Date.parse(version.validFrom) <= at) ?? rules[0];
}

export function heightAt(points: readonly Point[], at: number): number | undefined {
  const next = points.findIndex((point) => point.at >= at);
  const later = points[next];
  if (later === undefined) {
    return undefined;
  }

  const earlier = points[next - 1];
  if (earlier === undefined) {
    return later.at === at ? later.height : undefined;
  }

  const phase = (Math.PI * (at - earlier.at)) / (later.at - earlier.at);
  return (earlier.height + later.height) / 2 + ((earlier.height - later.height) / 2) * Math.cos(phase);
}

/** The curve over a period, sampled where the tide is known. */
export function curve(points: readonly Point[], from: number, to: number): Point[] {
  const samples: Point[] = [];
  for (let at = from; at <= to; at += SAMPLE) {
    const height = heightAt(points, at);
    if (height !== undefined) {
      samples.push({ at, height });
    }
  }

  return samples;
}

/** When the channel is deep enough for a ship of this draught to pass. */
export function passingWindows(
  tides: readonly TidePoint[],
  rules: readonly Rules[],
  draught: number,
  period: Span,
): Span[] {
  const windows: Span[] = [];
  let open: Span | undefined;
  for (const { at, height } of curve(toPoints(tides), period.start, period.end)) {
    const version = rulesAt(rules, at);
    const passes = version !== undefined && version.channelDepth + height - version.underKeelClearance >= draught - 0.0005;
    if (!passes) {
      open = undefined;
    } else if (open === undefined) {
      open = { start: at, end: at };
      windows.push(open);
    } else {
      open.end = at;
    }
  }

  return windows;
}

export function nextHighWater(tides: readonly TidePoint[], after: number): Point | undefined {
  const points = toPoints(tides);
  return points.find((point, index) => {
    const before = points[index - 1]?.height ?? -Infinity;
    const behind = points[index + 1]?.height ?? -Infinity;
    return point.at >= after && point.height > before && point.height > behind;
  });
}
