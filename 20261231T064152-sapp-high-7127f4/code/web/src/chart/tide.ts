import type { RulesResponse, TidePoint } from '../api/schema';
import { hoursAfter, VISIBLE_HOURS } from '../shared/time';

const STEPS_PER_HOUR = 12;

export interface TideMark {
  at: Date;
  height: number;
}

export interface MoveWindow {
  from: Date;
  to: Date;
}

/** Height in metres rounded to millimetres, or undefined where the points do not cover the moment. */
export function heightAt(tides: readonly TidePoint[], moment: Date): number | undefined {
  const time = moment.getTime();
  for (const [index, after] of tides.entries()) {
    const end = Date.parse(after.at);
    if (time === end) {
      return after.height;
    }
    const before = tides[index - 1];
    if (before && time < end && time > Date.parse(before.at)) {
      const start = Date.parse(before.at);
      const swing = Math.cos((Math.PI * (time - start)) / (end - start));
      const height = (before.height + after.height) / 2 + ((before.height - after.height) / 2) * swing;
      return Math.round(height * 1000) / 1000;
    }
  }
  return undefined;
}

/** The tide points that are higher, or lower, than the points next to them. */
export function turningPoints(tides: readonly TidePoint[], kind: 'high' | 'low'): TideMark[] {
  const sign = kind === 'high' ? 1 : -1;
  return tides
    .filter((point, index) => {
      const neighbours = [tides[index - 1], tides[index + 1]].filter((neighbour) => neighbour !== undefined);
      return neighbours.length > 0 && neighbours.every((neighbour) => sign * (point.height - neighbour.height) > 0);
    })
    .map((point) => ({ at: new Date(point.at), height: point.height }));
}

/** The first high water from now on, or from the start of the period when now is not in it. */
export function nextHighWater(tides: readonly TidePoint[], from: Date, now: Date): TideMark | undefined {
  const start = now >= from && now < hoursAfter(from, VISIBLE_HOURS) ? now : from;
  return turningPoints(tides, 'high').find((mark) => mark.at >= start);
}

/** Moments at an even distance from the start to the end of the period. */
export function samplePeriod(from: Date): Date[] {
  return Array.from({ length: VISIBLE_HOURS * STEPS_PER_HOUR + 1 }, (_, step) => hoursAfter(from, step / STEPS_PER_HOUR));
}

export function rulesAt(rules: readonly RulesResponse[], moment: Date): RulesResponse | undefined {
  return rules.findLast((version) => new Date(version.validFrom) <= moment) ?? rules[0];
}

/** When the channel is deep enough for a ship of this draught. */
export function moveWindows(tides: readonly TidePoint[], rules: readonly RulesResponse[], draught: number, from: Date): MoveWindow[] {
  const windows: MoveWindow[] = [];
  let open: MoveWindow | undefined;
  for (const moment of samplePeriod(from)) {
    const height = heightAt(tides, moment);
    const version = rulesAt(rules, moment);
    const floats = height !== undefined && version !== undefined && version.channelDepth + height >= draught + version.underKeelClearance - 1e-9;
    if (!floats) {
      open = undefined;
    } else if (open) {
      open.to = moment;
    } else {
      open = { from: moment, to: moment };
      windows.push(open);
    }
  }
  return windows.filter((window) => window.to > window.from);
}
