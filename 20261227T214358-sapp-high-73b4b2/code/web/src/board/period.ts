import type { Call } from '../api/harbour';
import { DAY, HOUR } from '../shared/time';

export const PERIOD = 48 * HOUR;

const FIRST_MOMENT = Date.parse('0001-01-01T00:00:00Z');
const LAST_MOMENT = Date.parse('9999-12-31T00:00:00Z');
const zone = /(Z|[+-]\d{2}:?\d{2})$/i;

/** Keeps a moment within the years that the API can read. */
export const clampToCalendar = (at: number) => Math.min(Math.max(at, FIRST_MOMENT), LAST_MOMENT);

/** The start of the period named in the URL, when it names one. */
export function parseFrom(text: string | undefined): number | undefined {
  if (text === undefined) {
    return undefined;
  }

  // Without a zone the time is UTC, not the zone of the browser.
  const at = Date.parse(text.includes('T') && !zone.test(text) ? `${text}Z` : text);
  return at >= FIRST_MOMENT && at <= LAST_MOMENT - PERIOD ? at : undefined;
}

/** Midnight UTC before the earliest ship that still needs a plan, or before now when none does. */
export function defaultFrom(calls: readonly Call[], now: number): number {
  const open = calls
    .filter((call) => call.status === 'Waiting' || call.status === 'NeedsReplan')
    .map((call) => Date.parse(call.requestedArrival));
  const first = open.length > 0 ? Math.min(...open) : now;
  return clampToCalendar(Math.min(Math.floor(first / DAY) * DAY, LAST_MOMENT - PERIOD));
}
