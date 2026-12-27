import type { Board, Rules, TidePoint } from '../api/client';

export interface Interval {
  from: number;
  to: number;
}

const SAMPLE = 5 * 60_000;

/** The rules in force at a moment; the first version for anything before it. */
export function rulesAt(rules: readonly Rules[], at: number): Rules | undefined {
  return rules.findLast((version) => Date.parse(version.validFrom) <= at) ?? rules[0];
}

/** The tide height between the two points around a moment, or undefined when there are none. */
export function tideHeight(tides: readonly TidePoint[], at: number): number | undefined {
  const next = tides.findIndex((point) => Date.parse(point.at) >= at);
  const after = tides[next];
  if (!after) {
    return undefined;
  }
  const end = Date.parse(after.at);
  const before = tides[next - 1];
  if (!before) {
    return end === at ? after.height : undefined;
  }
  const start = Date.parse(before.at);
  const phase = (Math.PI * (at - start)) / (end - start);
  return (before.height + after.height) / 2 + ((before.height - after.height) / 2) * Math.cos(phase);
}

/** The height the tide must reach for a ship of this draught to pass the channel. */
export function neededHeight(rules: Rules, draught: number): number {
  return draught + rules.underKeelClearance - rules.channelDepth;
}

function canPass(board: Board, draught: number, at: number): boolean {
  const height = tideHeight(board.tides, at);
  const rules = rulesAt(board.rules, at);
  return height !== undefined && rules !== undefined && Math.round(height * 1000) >= Math.round(neededHeight(rules, draught) * 1000);
}

/** When, within the period, the channel is deep enough for a ship of this draught. */
export function channelWindows(board: Board, draught: number, period: Interval): Interval[] {
  const windows: Interval[] = [];
  let open: number | undefined;
  for (let at = period.from; at <= period.to; at += SAMPLE) {
    if (canPass(board, draught, at)) {
      open ??= at;
    } else if (open !== undefined) {
      windows.push({ from: open, to: at - SAMPLE });
      open = undefined;
    }
  }
  return open === undefined ? windows : [...windows, { from: open, to: period.to }];
}

export function highWaters(tides: readonly TidePoint[]): TidePoint[] {
  return tides.filter((point, index) => {
    const neighbours = [tides[index - 1], tides[index + 1]].filter((other) => other !== undefined);
    return neighbours.length > 0 && neighbours.every((other) => other.height < point.height);
  });
}
