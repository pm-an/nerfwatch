import type { RulesResponse, TidePoint } from '../api/schema';
import { MINUTE, type Period } from '../shared/time';

const STEP = 5 * MINUTE;

interface Point {
  at: number;
  height: number;
}

const toPoints = (tides: readonly TidePoint[]): Point[] => tides.map((tide) => ({ at: Date.parse(tide.at), height: tide.height }));

/** Tide height in metres, rounded to millimetres, or null where the points do not cover the moment. */
export function tideHeight(tides: readonly TidePoint[], time: number): number | null {
  const points = toPoints(tides);
  const next = points.findIndex((point) => point.at >= time);
  const end = points[next];
  if (!end) {
    return null;
  }
  const start = points[next - 1];
  if (!start) {
    return end.at === time ? end.height : null;
  }
  const swing = Math.cos((Math.PI * (time - start.at)) / (end.at - start.at));
  return Math.round(((start.height + end.height) / 2 + ((start.height - end.height) / 2) * swing) * 1000) / 1000;
}

/** The first high water at the moment or later: a point above the one before or after it. */
export function nextHighWater(tides: readonly TidePoint[], time: number): Point | null {
  const points = toPoints(tides);
  return (
    points.find((point, index) => {
      const neighbour = points[index - 1] ?? points[index + 1];
      return point.at >= time && neighbour !== undefined && point.height > neighbour.height;
    }) ?? null
  );
}

/** The rules in force at the moment. The versions come in order of their start. */
export const rulesAt = (rules: readonly RulesResponse[], time: number) =>
  rules.findLast((version) => Date.parse(version.validFrom) <= time) ?? rules[0];

/** The tide that a ship needs in the channel at the moment. */
export function neededTide(rules: readonly RulesResponse[], draught: number, time: number): number {
  const inForce = rulesAt(rules, time);
  return inForce ? Math.round((draught + inForce.underKeelClearance - inForce.channelDepth) * 1000) / 1000 : 0;
}

/** The parts of the period in which the channel is deep enough for the ship. */
export function passableWindows(tides: readonly TidePoint[], rules: readonly RulesResponse[], draught: number, period: Period): Period[] {
  const windows: Period[] = [];
  for (let time = period.from; time < period.to; time += STEP) {
    const height = tideHeight(tides, time);
    if (height === null || height < neededTide(rules, draught, time)) {
      continue;
    }
    const current = windows.at(-1);
    if (current?.to === time) {
      current.to = time + STEP;
    } else {
      windows.push({ from: time, to: time + STEP });
    }
  }
  return windows;
}
