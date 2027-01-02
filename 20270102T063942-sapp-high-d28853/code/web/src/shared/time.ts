export const MINUTE_MS = 60_000;
export const HOUR_MS = 60 * MINUTE_MS;
export const DAY_MS = 24 * HOUR_MS;
export const PERIOD_MS = 48 * HOUR_MS;

// A day inside the calendar the API knows, so that a period and a step beyond it stay inside too.
const FIRST_START = Date.parse('0001-01-02T00:00:00Z');
const LAST_START = Date.parse('9999-12-29T00:00:00Z');

const monthName = new Intl.DateTimeFormat('en-US', { month: 'short', timeZone: 'UTC' });
const twoDigits = (value: number) => String(value).padStart(2, '0');

export const clampStart = (time: number) => Math.min(LAST_START, Math.max(FIRST_START, time));
export const startOfDay = (time: number) => Math.floor(time / DAY_MS) * DAY_MS;
export const toIso = (time: number) => new Date(time).toISOString();

export const formatDay = (time: number) => `${String(new Date(time).getUTCDate())} ${monthName.format(time)}`;

export function formatClock(time: number) {
  const date = new Date(time);
  return `${twoDigits(date.getUTCHours())}:${twoDigits(date.getUTCMinutes())}`;
}

export const formatMoment = (time: number) => `${formatDay(time)} ${formatClock(time)}`;

/** Reads `2027-03-01 16:45` as UTC; null for anything else, including dates that do not exist. */
export function parseArrival(text: string): number | null {
  const parts = /^(\d{4}-\d{2}-\d{2}) (\d{2}:\d{2})$/.exec(text.trim());
  if (!parts) {
    return null;
  }
  const iso = `${parts[1] ?? ''}T${parts[2] ?? ''}`;
  const time = Date.parse(`${iso}:00Z`);
  return !Number.isNaN(time) && toIso(time).startsWith(iso) ? time : null;
}
