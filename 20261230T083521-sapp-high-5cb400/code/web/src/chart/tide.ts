import type { Rules, TidePoint } from '../api/client';
import { MINUTE } from '../shared/time';

/** The same cosine curve the server plans with, for drawing. Null outside the points. */
export function heightAt(tides: TidePoint[], at: number): number | null {
  const next = tides.findIndex((tide) => Date.parse(tide.at) >= at);
  const after = tides[next];
  if (!after) {
    return null;
  }

  const t2 = Date.parse(after.at);
  const before = tides[next - 1];
  if (t2 === at) {
    return after.height;
  }

  if (!before) {
    return null;
  }

  const t1 = Date.parse(before.at);
  const phase = (Math.PI * (at - t1)) / (t2 - t1);
  return (before.height + after.height) / 2 + ((before.height - after.height) / 2) * Math.cos(phase);
}

export function highWaters(tides: TidePoint[]): TidePoint[] {
  return tides.filter((tide, index) => {
    const neighbours = [tides[index - 1], tides[index + 1]].filter((other) => other !== undefined);
    return neighbours.length > 0 && neighbours.every((other) => other.height < tide.height);
  });
}

export function rulesAt(rules: Rules[], at: number): Rules | undefined {
  const sorted = [...rules].sort((a, b) => Date.parse(a.validFrom) - Date.parse(b.validFrom));
  return sorted.findLast((version) => Date.parse(version.validFrom) <= at) ?? sorted[0];
}

export interface Window {
  from: number;
  to: number;
}

/** When the channel is deep enough for a ship with this draught, to five minutes. */
export function waterWindows(tides: TidePoint[], rules: Rules[], draught: number, from: number, to: number): Window[] {
  const step = 5 * MINUTE;
  const windows: Window[] = [];
  let open: Window | null = null;
  for (let at = from; at <= to; at += step) {
    const height = heightAt(tides, at);
    const inForce = rulesAt(rules, at);
    const deep =
      height !== null && inForce !== undefined && inForce.channelDepth + Math.round(height * 1000) / 1000 >= draught + inForce.underKeelClearance - 1e-9;
    if (!deep) {
      open = null;
    } else if (open) {
      open.to = at;
    } else {
      open = { from: at, to: at };
      windows.push(open);
    }
  }

  return windows;
}
