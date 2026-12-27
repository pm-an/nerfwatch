import type { Board, Rules } from '../api/client';
import { MINUTE } from '../time';

export interface TideMoment {
  at: number;
  height: number;
}

export interface Window {
  from: number;
  to: number;
}

const SAMPLE = 5 * MINUTE;

export const tideMoments = (tides: Board['tides']): TideMoment[] =>
  tides.map((point) => ({ at: Date.parse(point.at), height: point.height }));

/** The rules in force at a moment; the server sends the versions oldest first. */
export function rulesAt(rules: Rules[], moment: number): Rules | undefined {
  return rules.findLast((version) => Date.parse(version.validFrom) <= moment) ?? rules[0];
}

/** The cosine between the neighbouring tide points, in millimetres like the server. */
export function tideHeight(points: TideMoment[], at: number): number | null {
  const next = points.findIndex((point) => point.at >= at);
  const after = points[next];
  if (!after) {
    return null;
  }

  if (after.at === at) {
    return after.height;
  }

  const before = points[next - 1];
  if (!before) {
    return null;
  }

  const phase = (at - before.at) / (after.at - before.at);
  const height = (before.height + after.height) / 2 + ((before.height - after.height) / 2) * Math.cos(Math.PI * phase);
  return Math.round(height * 1000) / 1000;
}

export function highWaters(points: TideMoment[]): TideMoment[] {
  return points.filter((point, index) => {
    const before = points[index - 1];
    const after = points[index + 1];
    return (before !== undefined || after !== undefined)
      && point.height > (before?.height ?? -Infinity)
      && point.height > (after?.height ?? -Infinity);
  });
}

/** The tide a ship of this draught needs to pass the channel. */
export const channelTideNeeded = (rules: Rules, draught: number): number =>
  Math.round((draught + rules.underKeelClearance - rules.channelDepth) * 1000) / 1000;

/** The parts of a period in which the channel is deep enough for the ship. */
export function passableWindows(board: Board, draught: number, period: Window): Window[] {
  const points = tideMoments(board.tides);
  const windows: Window[] = [];
  let open: Window | null = null;
  for (let at = period.from; at <= period.to; at += SAMPLE) {
    const height = tideHeight(points, at);
    const rules = rulesAt(board.rules, at);
    if (height === null || !rules || height < channelTideNeeded(rules, draught)) {
      open = null;
    } else if (open) {
      open.to = at;
    } else {
      open = { from: at, to: at };
      windows.push(open);
    }
  }

  return windows.filter((window) => window.to > window.from);
}
