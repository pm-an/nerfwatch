import type { RulesResponse, TidePoint } from '../api/schema';
import { MINUTE } from '../time/time';

const SAMPLE = 5 * MINUTE;

export interface Water {
  at: number;
  height: number;
}

export interface Passage {
  from: number;
  to: number;
}

export function toWaters(tides: TidePoint[]): Water[] {
  return tides.map((tide) => ({ at: Date.parse(tide.at), height: tide.height }));
}

/** The height between two points, along the cosine of the harbour rules. */
export function tideAt(waters: Water[], at: number): number | undefined {
  const next = waters.findIndex((water) => water.at >= at);
  const after = waters[next];
  if (after?.at === at) {
    return after.height;
  }
  const before = waters[next - 1];
  if (!after || !before) {
    return undefined;
  }
  const passed = (at - before.at) / (after.at - before.at);
  return (before.height + after.height) / 2 + ((before.height - after.height) / 2) * Math.cos(Math.PI * passed);
}

/** The curve in small steps, only where the tide is known. */
export function sampleTide(waters: Water[], from: number, to: number): Water[] {
  const samples: Water[] = [];
  for (let at = from; at <= to; at += SAMPLE) {
    const height = tideAt(waters, at);
    if (height !== undefined) {
      samples.push({ at, height });
    }
  }
  return samples;
}

export function isHighWater(waters: Water[], index: number): boolean {
  const height = waters[index]?.height ?? -Infinity;
  const neighbours = [waters[index - 1], waters[index + 1]].filter((water) => water !== undefined);
  return neighbours.length > 0 && neighbours.every((water) => water.height < height);
}

export function nextHighWater(waters: Water[], from: number): Water | undefined {
  return waters.find((water, index) => water.at >= from && isHighWater(waters, index));
}

export function rulesAt(rules: RulesResponse[], at: number): RulesResponse | undefined {
  return rules.findLast((version) => Date.parse(version.validFrom) <= at) ?? rules[0];
}

/** Whole millimetres, the measure in which the harbour rules compare depths. */
const millimetres = (metres: number): number => Math.round(metres * 1000);

/** When the channel is deep enough for a ship: the water a planner looks for first. */
export function findPassages(samples: Water[], rules: RulesResponse[], draught: number): Passage[] {
  const passages: Passage[] = [];
  let open: Passage | undefined;
  for (const { at, height } of samples) {
    const version = rulesAt(rules, at);
    if (!version || millimetres(version.channelDepth) + millimetres(height) < millimetres(draught) + millimetres(version.underKeelClearance)) {
      open = undefined;
    } else if (open) {
      open.to = at;
    } else {
      open = { from: at, to: at };
      passages.push(open);
    }
  }
  return passages;
}
