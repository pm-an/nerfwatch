export const MINUTE = 60_000;
export const HOUR = 60 * MINUTE;
export const DAY = 24 * HOUR;

const twoDigits = (value: number) => String(value).padStart(2, '0');

export function formatDay(time: number): string {
  const date = new Date(time);
  return `${String(date.getUTCDate())} ${date.toLocaleString('en-US', { month: 'short', timeZone: 'UTC' })}`;
}

export function formatClock(time: number): string {
  const date = new Date(time);
  return `${twoDigits(date.getUTCHours())}:${twoDigits(date.getUTCMinutes())}`;
}

export function formatTime(time: number): string {
  return `${formatDay(time)} ${formatClock(time)}`;
}

/** Reads a time such as 2027-03-01 16:45 in UTC, or gives null when it is not one. */
export function parseEnteredTime(text: string): number | null {
  const match = /^(\d{4}-\d{2}-\d{2}) (\d{2}:\d{2})$/.exec(text.trim());
  if (!match) {
    return null;
  }
  const iso = `${match[1] ?? ''}T${match[2] ?? ''}:00.000Z`;
  const time = Date.parse(iso);
  // A date such as 30 February is moved to March instead of refused.
  return !Number.isNaN(time) && new Date(time).toISOString() === iso ? time : null;
}

export function startOfDay(time: number): number {
  return Math.floor(time / DAY) * DAY;
}
