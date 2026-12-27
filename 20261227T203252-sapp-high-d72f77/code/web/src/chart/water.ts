import type { Rules, TidePoint } from '../api/client';
import { hour, minute, type Period } from '../time';

const sampleStep = 10 * minute;

export interface Sample {
  at: number;
  height: number;
}

const toSample = (point: TidePoint): Sample => ({ at: Date.parse(point.at), height: point.height });

/** The tide between the neighbouring points, on a cosine, or undefined outside them. */
export const tideHeight = (points: readonly Sample[], at: number): number | undefined => {
  const next = points.findIndex((point) => point.at >= at);
  const after = points[next];
  if (after?.at === at) {
    return after.height;
  }
  const before = points[next - 1];
  if (!after || !before) {
    return undefined;
  }
  const phase = (at - before.at) / (after.at - before.at);
  return (before.height + after.height) / 2 + ((before.height - after.height) / 2) * Math.cos(Math.PI * phase);
};

/** The curve over a period, in the stretches where the tide is known. */
export const tideCurve = (tides: readonly TidePoint[], period: Period): Sample[] => {
  const points = tides.map(toSample);
  const samples: Sample[] = [];
  for (let at = period.from; at <= period.to; at += sampleStep) {
    const height = tideHeight(points, at);
    if (height !== undefined) {
      samples.push({ at, height });
    }
  }
  return samples;
};

/** Splits the curve where the tide is unknown, so that nothing is drawn across a gap. */
export const stretches = (curve: readonly Sample[]) =>
  curve.reduce<Sample[][]>((all, sample) => {
    const last = all.at(-1);
    const previous = last?.at(-1);
    if (last && previous && sample.at - previous.at <= hour) {
      last.push(sample);
    } else {
      all.push([sample]);
    }
    return all;
  }, []);

export const highWaters = (tides: readonly TidePoint[]): Sample[] =>
  tides.map(toSample).filter((point, index, points) => {
    const neighbours = [points[index - 1], points[index + 1]].filter((other) => other !== undefined);
    return neighbours.length > 0 && neighbours.every((other) => other.height < point.height);
  });

export const rulesAt = (rules: readonly Rules[], at: number): Rules | undefined =>
  rules.findLast((version) => Date.parse(version.validFrom) <= at) ?? rules[0];

export const transitLength = (rules: readonly Rules[], arrival: number) => (rulesAt(rules, arrival)?.transitMinutes ?? 0) * minute;

/** The height the channel tide must reach before a ship of this draught can pass. */
export const neededTide = (rules: Rules, draught: number) => draught + rules.underKeelClearance - rules.channelDepth;

/** The times at which the channel is deep enough for a ship of this draught. */
export const passingWindows = (curve: readonly Sample[], rules: readonly Rules[], draught: number): Period[] => {
  const windows: Period[] = [];
  let open: Period | undefined;
  for (const sample of curve) {
    const inForce = rulesAt(rules, sample.at);
    // Compared in millimetres, as the rules compare.
    const passes = inForce !== undefined && Math.round(sample.height * 1000) >= Math.round(neededTide(inForce, draught) * 1000);
    if (!passes) {
      open = undefined;
    } else if (open && sample.at - open.to <= sampleStep) {
      open.to = sample.at;
    } else {
      open = { from: sample.at, to: sample.at };
      windows.push(open);
    }
  }
  return windows.filter((window) => window.to > window.from);
};
