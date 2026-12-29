export const MINUTE = 60_000;
export const HOUR = 60 * MINUTE;
export const DAY = 24 * HOUR;
export const PERIOD = 2 * DAY;

const EARLIEST_START = Date.parse('0001-01-01T00:00:00Z');
const LATEST_START = Date.parse('9999-12-29T00:00:00Z');

const monthName = new Intl.DateTimeFormat('en-US', { month: 'short', timeZone: 'UTC' });
const pad = (value: number) => String(value).padStart(2, '0');

export const toIso = (time: number) => new Date(time).toISOString();

export const startOfDay = (time: number) => Math.floor(time / DAY) * DAY;

/** A period start the calendar of the API has room for. */
export const clampStart = (time: number) => Math.min(Math.max(time, EARLIEST_START), LATEST_START);

export function parseTime(text: string | undefined): number | undefined {
  const time = Date.parse(text ?? '');
  return Number.isNaN(time) ? undefined : time;
}

export function formatDay(time: number): string {
  const date = new Date(time);
  return `${String(date.getUTCDate())} ${monthName.format(date)}`;
}

export function formatClock(time: number): string {
  const date = new Date(time);
  return `${pad(date.getUTCHours())}:${pad(date.getUTCMinutes())}`;
}

/** For example `1 Mar 16:45`. */
export const formatTime = (time: number) => `${formatDay(time)} ${formatClock(time)}`;

/** The format of the arrival field, for example `2027-03-01 16:45`. */
export const formatEntry = (time: number) => toIso(time).slice(0, 16).replace('T', ' ');

export function parseEntry(text: string): number | undefined {
  const match = /^(\d{4}-\d{2}-\d{2}) (\d{2}:\d{2})$/.exec(text.trim());
  if (!match) {
    return undefined;
  }
  const time = parseTime(`${match[1] ?? ''}T${match[2] ?? ''}:00Z`);
  // A day that does not exist, such as 30 February, would otherwise roll over into the next month.
  return time !== undefined && formatEntry(time) === text.trim() ? time : undefined;
}
