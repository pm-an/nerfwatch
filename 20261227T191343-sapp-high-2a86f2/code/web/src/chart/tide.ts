import type { CallResponse, RulesResponse, TidePoint } from '../api/schema';
import { minute } from '../shared/time';

export interface Water {
  at: number;
  height: number;
}

export interface Span {
  from: number;
  to: number;
}

const sampleEvery = 5 * minute;

export const toWater = (points: readonly TidePoint[]): Water[] => points.map(({ at, height }) => ({ at: Date.parse(at), height }));

/** The height in metres to the millimetre, or null where no tide is known. */
export function heightAt(tide: readonly Water[], time: number): number | null {
  const next = tide.findIndex((point) => point.at >= time);
  const after = tide[next];
  if (!after) {
    return null;
  }
  if (after.at === time) {
    return after.height;
  }
  const before = tide[next - 1];
  if (!before) {
    return null;
  }
  const progress = (time - before.at) / (after.at - before.at);
  const height = (before.height + after.height) / 2 + ((before.height - after.height) / 2) * Math.cos(Math.PI * progress);
  return Math.round(height * 1000) / 1000;
}

export function sampleTide(tide: readonly Water[], period: Span): Water[] {
  const samples: Water[] = [];
  for (let at = period.from; at <= period.to; at += sampleEvery) {
    const height = heightAt(tide, at);
    if (height !== null) {
      samples.push({ at, height });
    }
  }
  return samples;
}

const isHigh = (tide: readonly Water[], index: number): boolean => {
  const height = tide[index]?.height ?? -Infinity;
  const neighbours = [tide[index - 1], tide[index + 1]].filter((point) => point !== undefined);
  return neighbours.length > 0 && neighbours.every((point) => point.height < height);
};

export const nextHighWater = (tide: readonly Water[], from: number): Water | undefined =>
  tide.find((point, index) => point.at >= from && isHigh(tide, index));

export function rulesAt(rules: readonly RulesResponse[], time: number): RulesResponse | undefined {
  const ordered = rules.toSorted((a, b) => Date.parse(a.validFrom) - Date.parse(b.validFrom));
  return ordered.findLast((version) => Date.parse(version.validFrom) <= time) ?? ordered[0];
}

export const transitAt = (rules: readonly RulesResponse[], time: number): number => (rulesAt(rules, time)?.transitMinutes ?? 0) * minute;

/** The tide the ship needs to pass the channel. */
export function neededTide(call: CallResponse, rules: readonly RulesResponse[], time: number): number {
  const inForce = rulesAt(rules, time);
  return inForce ? call.draught + inForce.underKeelClearance - inForce.channelDepth : Infinity;
}

/** The spans of the period in which the channel is deep enough for the ship. */
export function passableSpans(call: CallResponse, tide: readonly Water[], rules: readonly RulesResponse[], period: Span): Span[] {
  const spans: Span[] = [];
  for (const { at, height } of sampleTide(tide, period)) {
    // Metres to the millimetre are not exact in binary, so half a millimetre settles a tie.
    if (height + 0.0005 < neededTide(call, rules, at)) {
      continue;
    }
    const last = spans.at(-1);
    if (last && at - last.to <= sampleEvery) {
      last.to = at;
    } else {
      spans.push({ from: at, to: at });
    }
  }
  return spans.filter((span) => span.to > span.from);
}
