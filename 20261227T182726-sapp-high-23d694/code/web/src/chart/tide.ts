import type { RulesResponse, TidePoint } from '../api/schema';
import type { Period } from '../board/period';
import { minuteMs } from '../time/time';

export interface TideMark {
  at: number;
  height: number;
}

const windowStep = 5 * minuteMs;

export function readTides(points: readonly TidePoint[]): TideMark[] {
  return points.map((point) => ({ at: Date.parse(point.at), height: point.height }));
}

/** The height by the cosine between two neighbouring points, or undefined where no points are known. */
export function tideHeight(tides: readonly TideMark[], at: number): number | undefined {
  const next = tides.findIndex((tide) => tide.at >= at);
  const after = tides[next];
  if (after === undefined || after.at === at) {
    return after?.height;
  }
  const before = tides[next - 1];
  if (before === undefined) {
    return undefined;
  }
  const progress = (at - before.at) / (after.at - before.at);
  return (before.height + after.height) / 2 + ((before.height - after.height) / 2) * Math.cos(Math.PI * progress);
}

export function nextHighWater(tides: readonly TideMark[], from: number): TideMark | undefined {
  return tides.find((tide, index) => {
    const neighbours = [tides[index - 1], tides[index + 1]].filter((neighbour) => neighbour !== undefined);
    return tide.at >= from && neighbours.length > 0 && neighbours.every((neighbour) => neighbour.height < tide.height);
  });
}

export function rulesAt(rules: readonly RulesResponse[], at: number): RulesResponse | undefined {
  return rules.findLast((version) => Date.parse(version.validFrom) <= at) ?? rules[0];
}

/** The tide a ship needs in the channel. */
export function neededTide(rules: RulesResponse, draught: number): number {
  return draught + rules.underKeelClearance - rules.channelDepth;
}

/** The parts of a period in which the channel is deep enough for a ship. */
export function passageWindows(tides: readonly TideMark[], rules: readonly RulesResponse[], draught: number, period: Period): Period[] {
  const windows: Period[] = [];
  let open: Period | undefined;
  for (let at = period.from; at <= period.to; at += windowStep) {
    const height = tideHeight(tides, at);
    const version = rulesAt(rules, at);
    if (height === undefined || version === undefined || height < neededTide(version, draught)) {
      open = undefined;
    } else if (open === undefined) {
      open = { from: at, to: at };
      windows.push(open);
    } else {
      open.to = at;
    }
  }
  return windows.filter((window) => window.to > window.from);
}
