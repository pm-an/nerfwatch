export const MINUTE = 60_000;
export const HOUR = 60 * MINUTE;
export const DAY = 24 * HOUR;

/** How much time the board shows at once. */
export const PERIOD = 2 * DAY;

const FIRST_START = Date.parse('0001-01-01T00:00:00Z');
const LAST_START = Date.parse('9999-12-29T00:00:00Z');

const monthName = new Intl.DateTimeFormat('en-US', { month: 'short', timeZone: 'UTC' });

const twoDigits = (value: number) => String(value).padStart(2, '0');

export const toIso = (time: number) => new Date(time).toISOString();

export const formatDay = (time: number) => `${String(new Date(time).getUTCDate())} ${monthName.format(time)}`;

export const formatClock = (time: number) =>
  `${twoDigits(new Date(time).getUTCHours())}:${twoDigits(new Date(time).getUTCMinutes())}`;

export const formatTime = (time: number) => `${formatDay(time)} ${formatClock(time)}`;

export const midnightAtOrBefore = (time: number) => Math.floor(time / DAY) * DAY;

/** A start for which the whole period can still be asked for. */
export const clampStart = (time: number) => Math.min(Math.max(time, FIRST_START), LAST_START);

/** The ISO time for an entry like `2027-03-01 16:45`, or null when it is not one. */
export function parseEntry(entry: string): string | null {
  const match = /^(\d{4}-\d{2}-\d{2}) (\d{2}:\d{2})$/.exec(entry.trim());
  if (!match) {
    return null;
  }
  const iso = `${match[1] ?? ''}T${match[2] ?? ''}:00`;
  const time = Date.parse(`${iso}Z`);
  // A day such as 30 February would silently move on to March.
  return !Number.isNaN(time) && toIso(time).startsWith(iso) ? `${iso}Z` : null;
}
