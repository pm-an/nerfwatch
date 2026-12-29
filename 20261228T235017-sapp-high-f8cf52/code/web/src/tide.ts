import type { Call, Rules, TidePoint } from './api/client';
import { MINUTE } from './time';

export interface Tide {
  at: number;
  height: number;
}

export interface Span {
  from: number;
  to: number;
}

export const toTides = (points: readonly TidePoint[]): Tide[] =>
  points.map((point) => ({ at: Date.parse(point.at), height: point.height })).sort((left, right) => left.at - right.at);

/** The height between two tide points follows half a cosine; undefined outside the points. */
export function heightAt(tides: readonly Tide[], time: number): number | undefined {
  const next = tides.findIndex((tide) => tide.at >= time);
  const after = tides[next];
  if (!after) {
    return undefined;
  }
  if (after.at === time) {
    return after.height;
  }
  const before = tides[next - 1];
  if (!before) {
    return undefined;
  }
  const phase = (Math.PI * (time - before.at)) / (after.at - before.at);
  const height = (before.height + after.height) / 2 + ((before.height - after.height) / 2) * Math.cos(phase);
  return Math.round(height * 1000) / 1000;
}

export function rulesAt(rules: readonly Rules[], time: number): Rules | undefined {
  const ordered = [...rules].sort((left, right) => Date.parse(left.validFrom) - Date.parse(right.validFrom));
  return ordered.findLast((version) => Date.parse(version.validFrom) <= time) ?? ordered[0];
}

/** When the channel is deep enough for the ship to come in or leave. */
export function movingWindows(call: Call, rules: readonly Rules[], tides: readonly Tide[], period: Span): Span[] {
  const windows: Span[] = [];
  let open: number | undefined;
  for (let time = period.from; time <= period.to; time += MINUTE) {
    const height = heightAt(tides, time);
    const version = rulesAt(rules, time);
    const moves =
      height !== undefined && version !== undefined && version.channelDepth + height >= call.draught + version.underKeelClearance - 1e-9;
    if (moves) {
      open ??= time;
    } else if (open !== undefined) {
      windows.push({ from: open, to: time - MINUTE });
      open = undefined;
    }
  }
  return open === undefined ? windows : [...windows, { from: open, to: period.to }];
}

export function highWaters(tides: readonly Tide[]): Tide[] {
  return tides.filter((tide, index) => {
    const before = tides[index - 1];
    const after = tides[index + 1];
    return (before !== undefined || after !== undefined)
      && tide.height > (before?.height ?? -Infinity)
      && tide.height > (after?.height ?? -Infinity);
  });
}
