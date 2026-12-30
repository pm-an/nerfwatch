import type { Call } from '../api/client';
import { DAY, startOfDay } from '../shared/time';

export interface Period {
  from: number;
  to: number;
}

export const isWithoutPlan = (call: Call) => call.status === 'Waiting' || call.status === 'NeedsReplan';

export function periodFrom(from: number): Period {
  return { from, to: from + 2 * DAY };
}

/** The first day of the calls that wait or need a new plan, or today when there are none. */
export function defaultStart(calls: Call[], now: number): number {
  const requested = calls.filter(isWithoutPlan).map((call) => Date.parse(call.requestedArrival));
  return startOfDay(requested.length > 0 ? Math.min(...requested) : now);
}
