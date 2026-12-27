import type { Call, Rules, TidePoint } from '../api/client';

export interface TideMark {
  at: number;
  height: number;
}

export interface Span {
  from: number;
  to: number;
}

const FIVE_MINUTES = 5 * 60_000;

export const tideMarks = (points: readonly TidePoint[]): TideMark[] =>
  points.map((point) => ({ at: Date.parse(point.at), height: point.height })).sort((one, other) => one.at - other.at);

/** The height between two neighbouring points follows half a cosine. Outside the points it is unknown. */
export function tideHeight(marks: readonly TideMark[], at: number): number | null {
  const next = marks.find((mark) => mark.at >= at);
  if (next?.at === at) {
    return next.height;
  }
  const before = marks.findLast((mark) => mark.at < at);
  if (!next || !before) {
    return null;
  }
  const phase = (Math.PI * (at - before.at)) / (next.at - before.at);
  return (before.height + next.height) / 2 + ((before.height - next.height) / 2) * Math.cos(phase);
}

/** The points that are higher than the points beside them. */
export const highWaters = (marks: readonly TideMark[]): TideMark[] =>
  marks.filter((mark, index) => {
    const beside = [marks[index - 1], marks[index + 1]].filter((other) => other !== undefined);
    return beside.length > 0 && beside.every((other) => other.height < mark.height);
  });

export const rulesAt = (rules: readonly Rules[], at: number): Rules | undefined => {
  const versions = rules.toSorted((one, other) => Date.parse(one.validFrom) - Date.parse(other.validFrom));
  return versions.findLast((version) => Date.parse(version.validFrom) <= at) ?? versions[0];
};

/** The tide a ship needs in the channel, by the rules valid at a moment. */
export function neededTide(call: Pick<Call, 'draught'>, rules: readonly Rules[], at: number): number | null {
  const version = rulesAt(rules, at);
  return version ? call.draught + version.underKeelClearance - version.channelDepth : null;
}

/** When the channel is deep enough for a ship to move, in steps of five minutes. */
export function passableSpans(call: Pick<Call, 'draught'>, rules: readonly Rules[], marks: readonly TideMark[], view: Span): Span[] {
  const spans: Span[] = [];
  let open: Span | null = null;
  for (let at = view.from; at <= view.to; at += FIVE_MINUTES) {
    const height = tideHeight(marks, at);
    const needed = neededTide(call, rules, at);
    if (height === null || needed === null || Math.round(height * 1000) < Math.round(needed * 1000)) {
      open = null;
    } else if (open) {
      open.to = at;
    } else {
      open = { from: at, to: at };
      spans.push(open);
    }
  }
  return spans.filter((span) => span.to > span.from);
}
