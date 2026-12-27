import type { CallResponse } from '../api/schema';
import { dayMs, toIso } from '../time/time';

export interface Period {
  from: number;
  to: number;
}

const visibleDays = 2;
const daysAround = 14;
const longestRequestDays = 31;
const firstMoment = Date.parse('0001-01-01T00:00:00Z');
const lastMoment = Date.parse('9999-12-31T23:59:59Z');

export function periodFrom(from: number): Period {
  const start = Math.min(Math.max(from, firstMoment), lastMoment - dayMs);
  return { from: start, to: start + visibleDays * dayMs };
}

export function movePeriod(period: Period, days: number): Period {
  return periodFrom(period.from + days * dayMs);
}

/** The longest period the API answers for, with the given one inside. */
export function widePeriod(period: Period): Period {
  const { from } = movePeriod(period, -daysAround);
  return { from, to: from + longestRequestDays * dayMs };
}

/** The API knows no time after the year 9999, although the chart can reach past it. */
export function toRequest(period: Period): { from: string; to: string } {
  return { from: toIso(period.from), to: toIso(Math.min(period.to, lastMoment)) };
}

export function midnightBefore(time: number): number {
  return Math.floor(time / dayMs) * dayMs;
}

/** The day of the first ship that still needs a place, or today when every ship has one. */
export function defaultFrom(openCalls: readonly CallResponse[], now: number): number {
  const requested = openCalls.map((call) => Date.parse(call.requestedArrival));
  return midnightBefore(requested.length === 0 ? now : Math.min(...requested));
}
