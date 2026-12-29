import type { Rules, TidePoint } from '../api/client';
import { parseTime } from './time';

export interface Tide {
  at: number;
  height: number;
}

export interface Interval {
  from: number;
  to: number;
}

export const toTides = (points: readonly TidePoint[]): Tide[] =>
  points.map((point) => ({ at: parseTime(point.at) ?? 0, height: point.height })).sort((a, b) => a.at - b.at);

/** The rules in force at a moment; before the first version starts, the first. */
export function rulesAt(rules: readonly Rules[], time: number): Rules | undefined {
  const ordered = [...rules].sort((a, b) => Date.parse(a.validFrom) - Date.parse(b.validFrom));
  return ordered.filter((version) => Date.parse(version.validFrom) <= time).at(-1) ?? ordered[0];
}

export function heightBetween(first: Tide, second: Tide, time: number): number {
  const phase = (Math.PI * (time - first.at)) / (second.at - first.at);
  return (first.height + second.height) / 2 + ((first.height - second.height) / 2) * Math.cos(phase);
}

/** The part of one rise or fall of the tide that reaches the height. */
function reaching(first: Tide, second: Tide, height: number): Interval | undefined {
  if (Math.min(first.height, second.height) >= height) {
    return { from: first.at, to: second.at };
  }
  if (Math.max(first.height, second.height) < height) {
    return undefined;
  }
  const cosine = (2 * height - first.height - second.height) / (first.height - second.height);
  const crossing = first.at + (Math.acos(cosine) / Math.PI) * (second.at - first.at);
  return first.height >= height ? { from: first.at, to: crossing } : { from: crossing, to: second.at };
}

/** When, within the period, the channel is deep enough for a ship of this draught to move. */
export function movingWindows(tides: readonly Tide[], rules: readonly Rules[], draught: number, period: Interval): Interval[] {
  const changes = rules.map((version) => Date.parse(version.validFrom));
  const edges = [period.from, ...changes.filter((at) => at > period.from && at < period.to).sort((a, b) => a - b), period.to];
  const windows: Interval[] = [];

  edges.slice(1).forEach((end, index) => {
    const start = edges[index] ?? period.from;
    const version = rulesAt(rules, start);
    if (!version) {
      return;
    }
    const height = draught + version.underKeelClearance - version.channelDepth;
    tides.slice(1).forEach((second, segment) => {
      const part = reaching(tides[segment] ?? second, second, height);
      const from = Math.max(part?.from ?? end, start);
      const to = Math.min(part?.to ?? start, end);
      if (from >= to) {
        return;
      }
      const last = windows.at(-1);
      if (last && from <= last.to) {
        last.to = to;
      } else {
        windows.push({ from, to });
      }
    });
  });
  return windows;
}
