import type { CallResponse, RulesResponse, TidePoint } from '../api/schema';
import { MINUTE } from '../time/time';

export interface TimeSpan {
  from: number;
  to: number;
}

interface KnownTide {
  time: number;
  height: number;
}

const SAMPLE_STEP = 5 * MINUTE;

function knownTides(tides: readonly TidePoint[]): KnownTide[] {
  return tides.map((point) => ({ time: Date.parse(point.at), height: point.height }));
}

/** The curve of the specification between two neighbouring points, or null where the tide is not known. */
export function tideHeight(tides: readonly TidePoint[], time: number): number | null {
  const known = knownTides(tides);
  const next = known.findIndex((point) => point.time >= time);
  const after = known[next];
  if (after?.time === time) {
    return after.height;
  }
  const before = known[next - 1];
  if (!after || !before) {
    return null;
  }
  const progress = (time - before.time) / (after.time - before.time);
  return (before.height + after.height) / 2 + ((before.height - after.height) / 2) * Math.cos(Math.PI * progress);
}

export interface TideSample {
  time: number;
  height: number | null;
}

export function sampleTide(tides: readonly TidePoint[], span: TimeSpan, step: number = SAMPLE_STEP): TideSample[] {
  const count = Math.floor((span.to - span.from) / step);
  return Array.from({ length: count + 1 }, (_, index) => span.from + index * step).map((time) => ({
    time,
    height: tideHeight(tides, time),
  }));
}

/** The first high water from a moment on. A point is a high water when it is above the points next to it. */
export function nextHighWater(tides: readonly TidePoint[], from: number): KnownTide | null {
  const known = knownTides(tides);
  return (
    known.find((point, index) => {
      const neighbours = [known[index - 1], known[index + 1]].filter((neighbour) => neighbour !== undefined);
      return point.time >= from && neighbours.length > 0 && neighbours.every((neighbour) => neighbour.height < point.height);
    }) ?? null
  );
}

/** The version valid at a moment, as the API picks it: the last one that has started. */
export function rulesAt(rules: readonly RulesResponse[], time: number): RulesResponse | undefined {
  return rules.findLast((version) => Date.parse(version.validFrom) <= time) ?? rules[0];
}

/** The parts of a period in which the channel is deep enough for a ship. */
export function passableSpans(
  call: CallResponse,
  tides: readonly TidePoint[],
  rules: readonly RulesResponse[],
  period: TimeSpan,
): TimeSpan[] {
  const spans: TimeSpan[] = [];
  let open: TimeSpan | null = null;
  for (const { time, height } of sampleTide(tides, period)) {
    const inForce = rulesAt(rules, time);
    const isDeepEnough =
      height !== null && inForce !== undefined && inForce.channelDepth + height >= call.draught + inForce.underKeelClearance;
    if (!isDeepEnough) {
      open = null;
    } else if (open) {
      open.to = time;
    } else {
      open = { from: time, to: time };
      spans.push(open);
    }
  }
  return spans.filter((span) => span.to > span.from);
}
