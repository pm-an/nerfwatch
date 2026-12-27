export const minute = 60_000;
export const hour = 60 * minute;
export const day = 24 * hour;

const lastMoment = Date.UTC(9999, 11, 31, 23, 59, 59);
const inputPattern = /^(\d{4}-\d{2}-\d{2}) (\d{2}:\d{2})$/;
const monthName = new Intl.DateTimeFormat('en-US', { month: 'short', timeZone: 'UTC' });

export function startOfDay(time: number): number {
  return Math.floor(time / day) * day;
}

/** ISO time without the milliseconds, never beyond the last year the API knows. */
export function toIso(time: number): string {
  return new Date(Math.min(time, lastMoment)).toISOString().replace('.000Z', 'Z');
}

export function formatDay(time: number): string {
  const date = new Date(time);
  return `${String(date.getUTCDate())} ${monthName.format(date)}`;
}

export function formatClock(time: number): string {
  return new Date(time).toISOString().slice(-13, -8);
}

/** A moment as planners read it: 1 Mar 16:45. */
export function formatTime(time: number): string {
  return `${formatDay(time)} ${formatClock(time)}`;
}

/** A moment as planners type it: 2027-03-01 16:45. */
export function formatInput(time: number): string {
  return new Date(time).toISOString().slice(0, 16).replace('T', ' ');
}

/** The typed moment, or undefined when it has another format or does not exist. */
export function parseInput(text: string): number | undefined {
  const match = inputPattern.exec(text.trim());
  if (!match) {
    return undefined;
  }

  const time = Date.parse(`${match[1] ?? ''}T${match[2] ?? ''}:00Z`);
  return Number.isNaN(time) || formatInput(time) !== text.trim() ? undefined : time;
}
