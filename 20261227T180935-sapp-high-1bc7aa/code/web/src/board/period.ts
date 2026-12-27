import type { BoardResponse, CallResponse } from '../api/schema';
import { hour, startOfDay } from '../shared/time';

export interface Period {
  from: number;
  to: number;
}

const length = 48 * hour;

export function periodFrom(from: number): Period {
  return { from, to: from + length };
}

export function needsPlan(call: CallResponse): boolean {
  return call.status === 'Waiting' || call.status === 'NeedsReplan';
}

/** The day of the first ship that wants a plan, or today when no ship does. */
export function defaultStart(board: BoardResponse, today: number): number {
  const requested = board.calls.filter(needsPlan).map((call) => Date.parse(call.requestedArrival));
  return requested.length > 0 ? startOfDay(Math.min(...requested)) : today;
}
