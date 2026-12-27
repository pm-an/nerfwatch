import type { CallResponse, RulesResponse, TidePoint } from '../api/schema';
import { minute } from '../shared/time';

const windowStep = 5 * minute;

export interface Tide {
  at: number;
  height: number;
}

export interface Span {
  from: number;
  to: number;
}

export function readTides(points: TidePoint[]): Tide[] {
  return points.map((point) => ({ at: Date.parse(point.at), height: point.height })).sort((one, other) => one.at - other.at);
}

/** Tide height in metres, rounded to millimetres, or undefined when the points do not cover the moment. */
export function heightAt(tides: Tide[], at: number): number | undefined {
  const next = tides.findIndex((tide) => tide.at >= at);
  const after = tides[next];
  const before = tides[next - 1];
  if (!after || (!before && after.at !== at)) {
    return undefined;
  }

  if (!before || after.at === at) {
    return after.height;
  }

  const progress = (at - before.at) / (after.at - before.at);
  const height = (before.height + after.height) / 2 + ((before.height - after.height) / 2) * Math.cos(Math.PI * progress);
  return Math.round(height * 1000) / 1000;
}

/** The part of a period that the tide points cover. */
export function coveredPart(tides: Tide[], period: Span): Span | undefined {
  const from = Math.max(period.from, tides[0]?.at ?? Infinity);
  const to = Math.min(period.to, tides.at(-1)?.at ?? -Infinity);
  return from < to ? { from, to } : undefined;
}

export function isHighWater(tides: Tide[], index: number): boolean {
  const height = tides[index]?.height ?? -Infinity;
  const neighbours = [tides[index - 1], tides[index + 1]].filter((tide) => tide !== undefined);
  return neighbours.length > 0 && neighbours.every((tide) => tide.height < height);
}

export function nextHighWater(tides: Tide[], from: number): Tide | undefined {
  return tides.find((tide, index) => tide.at >= from && isHighWater(tides, index));
}

/** The rules in force at a moment, or the first ones for a moment before all of them. */
export function rulesAt(rules: RulesResponse[], at: number): RulesResponse | undefined {
  const versions = [...rules].sort((one, other) => Date.parse(one.validFrom) - Date.parse(other.validFrom));
  return versions.findLast((version) => Date.parse(version.validFrom) <= at) ?? versions[0];
}

/** The tide a ship needs to pass the channel. */
export function neededTide(rules: RulesResponse, call: CallResponse): number {
  return Math.round((call.draught + rules.underKeelClearance - rules.channelDepth) * 1000) / 1000;
}

/** When the channel has enough water for a ship. */
export function passageWindows(tides: Tide[], rules: RulesResponse[], call: CallResponse, period: Span): Span[] {
  const windows: Span[] = [];
  for (let at = period.from; at < period.to; at += windowStep) {
    const height = heightAt(tides, at);
    const version = rulesAt(rules, at);
    if (height === undefined || !version || height < neededTide(version, call)) {
      continue;
    }

    const last = windows.at(-1);
    if (last?.to === at) {
      last.to = at + windowStep;
    } else {
      windows.push({ from: at, to: at + windowStep });
    }
  }

  return windows;
}
