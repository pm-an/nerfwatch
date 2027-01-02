import type { Call, Rules, TidePoint } from '../api/client';
import { MINUTE_MS } from '../shared/time';

export interface Moment {
  at: number;
  height: number;
}

export interface Window {
  from: number;
  to: number;
}

const SAMPLE_MS = 5 * MINUTE_MS;

export const toMoments = (points: readonly TidePoint[]): Moment[] =>
  points.map((point) => ({ at: Date.parse(point.at), height: point.height }));

/** The height between two neighbouring points, rounded to millimetres; null where the points do not reach. */
export function tideHeight(points: readonly Moment[], time: number): number | null {
  const next = points.findIndex((point) => point.at >= time);
  const after = points[next];
  if (!after) {
    return null;
  }
  const before = after.at === time ? after : points[next - 1];
  if (!before) {
    return null;
  }
  const phase = after.at === before.at ? 0 : (time - before.at) / (after.at - before.at);
  const height = (before.height + after.height) / 2 + ((before.height - after.height) / 2) * Math.cos(Math.PI * phase);
  return Math.round(height * 1000) / 1000;
}

export const highWaters = (points: readonly Moment[]) =>
  points.filter((point, index) => {
    const neighbours = [points[index - 1], points[index + 1]].filter((other) => other !== undefined);
    return neighbours.length > 0 && neighbours.every((other) => other.height < point.height);
  });

export const rulesAt = (rules: readonly Rules[], time: number) =>
  rules.findLast((version) => Date.parse(version.validFrom) <= time) ?? rules[0];

/** The spans between two moments in which the channel is deep enough for a ship to pass. */
export function channelWindows(points: readonly Moment[], rules: readonly Rules[], call: Call, from: number, to: number): Window[] {
  const windows: Window[] = [];
  let open: Window | null = null;
  for (let time = from; time <= to; time += SAMPLE_MS) {
    const height = tideHeight(points, time);
    const version = rulesAt(rules, time);
    const deep = height !== null && version !== undefined && version.channelDepth + height >= call.draught + version.underKeelClearance;
    if (!deep) {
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
