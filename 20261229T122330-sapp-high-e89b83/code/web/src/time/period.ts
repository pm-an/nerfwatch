import type { CallResponse } from '../api/schema';
import { DAY } from './time';

export interface Period {
  start: number;
  end: number;
}

export const PERIOD = 2 * DAY;
export const PERIOD_STEP = DAY;

const FIRST_START = Date.parse('0001-01-01T00:00:00Z');
const LAST_END = Date.parse('9999-12-31T23:59:59Z');

/** The API knows the years 1 to 9999. */
export function limitStart(start: number): number {
  return Math.min(Math.max(start, FIRST_START), LAST_END - DAY + 1000);
}

export function periodEnd(start: number): number {
  return Math.min(start + PERIOD, LAST_END);
}

export function midnightBefore(at: number): number {
  return Math.floor(at / DAY) * DAY;
}

/** The period the page opens with: from the first ship that still needs a place, or from today. */
export function openingStart(calls: CallResponse[], now: number): number {
  const requested = calls.filter((call) => call.status === 'Waiting' || call.status === 'NeedsReplan').map((call) => Date.parse(call.requestedArrival));
  return limitStart(midnightBefore(requested.length > 0 ? Math.min(...requested) : now));
}
