import type { RulesResponse, TidePoint } from '../api/schema';
import { MINUTE } from '../time';

export interface Point {
  at: number;
  height: number;
}

export interface Span {
  from: number;
  to: number;
}

/** The step at which the curve is drawn and windows are found. */
export const SAMPLE = 5 * MINUTE;

export const toPoints = (tides: readonly TidePoint[]): Point[] =>
  tides.map((tide) => ({ at: Date.parse(tide.at), height: tide.height })).sort((a, b) => a.at - b.at);

/** The height on the cosine between the neighbouring points, or undefined where they do not reach. */
export function heightAt(points: readonly Point[], time: number): number | undefined {
  const next = points.findIndex((point) => point.at >= time);
  const after = points[next];
  if (!after) {
    return undefined;
  }
  if (after.at === time) {
    return after.height;
  }
  const before = points[next - 1];
  if (!before) {
    return undefined;
  }
  const phase = (Math.PI * (time - before.at)) / (after.at - before.at);
  const height = (before.height + after.height) / 2 + ((before.height - after.height) / 2) * Math.cos(phase);
  return Math.round(height * 1000) / 1000;
}

/** High or low water: a point above, or below, its neighbours. */
export function turnOf(points: readonly Point[], index: number): 'high' | 'low' | undefined {
  const point = points[index];
  const neighbours = [points[index - 1], points[index + 1]].filter((other) => other !== undefined);
  if (!point || neighbours.length === 0) {
    return undefined;
  }
  if (neighbours.every((other) => point.height > other.height)) {
    return 'high';
  }
  return neighbours.every((other) => point.height < other.height) ? 'low' : undefined;
}

export const nextHighWater = (points: readonly Point[], after: number): Point | undefined =>
  points.find((point, index) => point.at >= after && turnOf(points, index) === 'high');

export function rulesAt(rules: readonly RulesResponse[], time: number): RulesResponse | undefined {
  return rules.findLast((version) => Date.parse(version.validFrom) <= time) ?? rules[0];
}

/** The stretches of the span in which the channel is deep enough for the draught. */
export function movableWindows(points: readonly Point[], rules: readonly RulesResponse[], draught: number, span: Span): Span[] {
  const windows: Span[] = [];
  let open: Span | undefined;
  for (let time = span.from; time <= span.to; time += SAMPLE) {
    const height = heightAt(points, time);
    const version = rulesAt(rules, time);
    const movable =
      height !== undefined && version !== undefined && version.channelDepth + height - version.underKeelClearance >= draught;
    if (!movable) {
      open = undefined;
    } else if (open) {
      open.to = time;
    } else {
      open = { from: time, to: time };
      windows.push(open);
    }
  }
  return windows;
}
