import type { RulesResponse, TidePoint } from '../api/schema';
import { MINUTE, type Period } from '../shared/time';

const SAMPLE = 5 * MINUTE;

export interface Water {
  at: number;
  height: number;
}

export function toWater(tides: readonly TidePoint[]): Water[] {
  return tides.map((point) => ({ at: Date.parse(point.at), height: point.height }));
}

/** The height between two known points follows half a cosine. Null where the points do not reach. */
export function heightAt(points: readonly Water[], at: number): number | null {
  const next = points.findIndex((point) => point.at >= at);
  const after = points[next];
  const before = points[next - 1];
  if (!after) {
    return null;
  }
  if (after.at === at) {
    return after.height;
  }
  if (!before) {
    return null;
  }
  const phase = (Math.PI * (at - before.at)) / (after.at - before.at);
  return (before.height + after.height) / 2 + ((before.height - after.height) / 2) * Math.cos(phase);
}

export function sampleWater(points: readonly Water[], period: Period, step: number): Water[] {
  const samples: Water[] = [];
  for (let at = period.from; at <= period.to; at += step) {
    const height = heightAt(points, at);
    if (height !== null) {
      samples.push({ at, height });
    }
  }
  return samples;
}

export function isHighWater(points: readonly Water[], index: number): boolean {
  const height = points[index]?.height ?? -Infinity;
  return height > (points[index - 1]?.height ?? -Infinity) && height > (points[index + 1]?.height ?? -Infinity);
}

export function nextHighWater(points: readonly Water[], after: number): Water | undefined {
  return points.find((point, index) => point.at >= after && isHighWater(points, index));
}

export function rulesAt(versions: readonly RulesResponse[], at: number): RulesResponse | undefined {
  const inOrder = versions.toSorted((one, other) => Date.parse(one.validFrom) - Date.parse(other.validFrom));
  return inOrder.findLast((version) => Date.parse(version.validFrom) <= at) ?? inOrder[0];
}

/** When the channel is deep enough for a draught, in steps of five minutes. */
export function passableWindows(
  points: readonly Water[],
  versions: readonly RulesResponse[],
  draught: number,
  period: Period,
): Period[] {
  const windows: Period[] = [];
  let open: Period | null = null;
  for (const sample of sampleWater(points, period, SAMPLE)) {
    const rules = rulesAt(versions, sample.at);
    const depth = rules ? rules.channelDepth + sample.height - rules.underKeelClearance : -Infinity;
    // Heights count in whole millimetres, as in the rules of the harbour.
    if (Math.round((depth - draught) * 1000) < 0) {
      open = null;
    } else if (open) {
      open.to = sample.at;
    } else {
      open = { from: sample.at, to: sample.at };
      windows.push(open);
    }
  }
  return windows.filter((window) => window.to > window.from);
}
