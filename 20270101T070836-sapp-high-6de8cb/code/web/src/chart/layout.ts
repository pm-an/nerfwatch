import type { Rules } from '../api/client';
import { MINUTE, overlaps, type Period } from '../shared/time';
import { rulesAt } from './tide';

/** A stay to draw: a saved one, or one that is only suggested or proposed. */
export interface Visit {
  callId: string;
  vessel: string;
  berth: string;
  arrival: number;
  stayMinutes: number;
  kind: 'planned' | 'suggested' | 'proposed';
}

/** A part of the time axis, in percent from its left edge. */
export interface Span {
  left: number;
  width: number;
}

export interface Bar extends Visit {
  inbound: Span | undefined;
  stay: Span | undefined;
  outbound: Span | undefined;
  whole: Span;
}

export const percentOf = (time: number, period: Period): number => ((time - period.from) / (period.to - period.from)) * 100;

export function spanOf(part: Period, period: Period): Span | undefined {
  if (!overlaps(part, period)) {
    return undefined;
  }
  const left = percentOf(Math.max(part.from, period.from), period);
  return { left, width: percentOf(Math.min(part.to, period.to), period) - left };
}

/** The bars of the visits that reach into the period, transits included, in order of arrival. */
export function barsIn(visits: readonly Visit[], rules: readonly Rules[], period: Period): Bar[] {
  return visits
    .toSorted((first, second) => first.arrival - second.arrival)
    .flatMap((visit) => {
      const transit = (rulesAt(rules, visit.arrival)?.transitMinutes ?? 0) * MINUTE;
      const departure = visit.arrival + visit.stayMinutes * MINUTE;
      const whole = spanOf({ from: visit.arrival - transit, to: departure + transit }, period);
      if (!whole) {
        return [];
      }
      return [
        {
          ...visit,
          whole,
          inbound: spanOf({ from: visit.arrival - transit, to: visit.arrival }, period),
          stay: spanOf({ from: visit.arrival, to: departure }, period),
          outbound: spanOf({ from: departure, to: departure + transit }, period),
        },
      ];
    });
}

/** Where a label starts: at its span, or ending with it when the span is in the right half, so it always fits. */
export function labelStyle(span: Span): { paddingLeft: string } | { paddingRight: string; textAlign: 'right' } {
  return span.left < 50
    ? { paddingLeft: `${String(span.left)}%` }
    : { paddingRight: `${String(Math.max(0, 100 - span.left - span.width))}%`, textAlign: 'right' };
}

export const spanStyle = (span: Span): { left: string; width: string } => ({
  left: `${String(span.left)}%`,
  width: `${String(span.width)}%`,
});
