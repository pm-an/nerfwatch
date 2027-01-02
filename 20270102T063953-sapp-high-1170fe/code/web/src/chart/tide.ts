import type { RulesResponse, TidePoint } from '../api/schema';
import { minute, type Span } from '../shared/time';

export interface TideMark {
  at: number;
  height: number;
}

export const toMarks = (points: TidePoint[]): TideMark[] =>
  points.map((point) => ({ at: Date.parse(point.at), height: point.height })).sort((left, right) => left.at - right.at);

/** The height between two neighbouring points follows a cosine. Undefined outside the known points. */
export function heightAt(marks: TideMark[], at: number): number | undefined {
  const next = marks.findIndex((mark) => mark.at >= at);
  const after = marks[next];
  const before = marks[next - 1];
  if (!after || after.at === at || !before) {
    return after?.at === at ? after.height : undefined;
  }

  const swing = Math.cos((Math.PI * (at - before.at)) / (after.at - before.at));
  const height = (before.height + after.height) / 2 + ((before.height - after.height) / 2) * swing;
  return Math.round(height * 1000) / 1000;
}

/** The first high water from a moment on. The last known point counts when the water still rises towards it. */
export function nextHighWater(marks: TideMark[], from: number): TideMark | undefined {
  return marks.find((mark, index) => {
    const before = marks[index - 1];
    const after = marks[index + 1];
    return mark.at >= from && (before ?? after) !== undefined && mark.height > (before?.height ?? -Infinity) && mark.height > (after?.height ?? -Infinity);
  });
}

/** The version of the rules in force. Before the first version, that version counts. */
export function rulesAt(rules: RulesResponse[], at: number): RulesResponse | undefined {
  const versions = [...rules].sort((left, right) => Date.parse(left.validFrom) - Date.parse(right.validFrom));
  return versions.findLast((version) => Date.parse(version.validFrom) <= at) ?? versions[0];
}

/** The tide that a ship needs to pass the channel. */
export const tideNeeded = (rules: RulesResponse, draught: number) => draught + rules.underKeelClearance - rules.channelDepth;

/** The parts of a period in which the channel is deep enough for a ship, to the minute. */
export function passableSpans(marks: TideMark[], rules: RulesResponse[], draught: number, period: Span): Span[] {
  const spans: Span[] = [];
  let open: Span | undefined;
  for (let at = period.from; at < period.to; at += minute) {
    const height = heightAt(marks, at);
    const version = rulesAt(rules, at);
    if (height === undefined || !version || height < tideNeeded(version, draught) - 1e-9) {
      open = undefined;
    } else if (open) {
      open.to = at + minute;
    } else {
      open = { from: at, to: at + minute };
      spans.push(open);
    }
  }

  return spans;
}
