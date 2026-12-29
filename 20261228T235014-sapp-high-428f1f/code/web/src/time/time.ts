export const MINUTE = 60_000;
export const HOUR = 60 * MINUTE;
export const DAY = 24 * HOUR;

/** A stretch of time in milliseconds that includes its start and excludes its end. */
export interface Period {
  from: number;
  to: number;
}

const months = new Intl.DateTimeFormat('en-US', { month: 'short', timeZone: 'UTC' });
const minutePattern = /^\d{4}-\d{2}-\d{2} \d{2}:\d{2}$/;

export function midnightAtOrBefore(time: number): number {
  return Math.floor(time / DAY) * DAY;
}

export function formatDay(time: number): string {
  return `${String(new Date(time).getUTCDate())} ${months.format(time)}`;
}

export function formatClock(time: number): string {
  return new Date(time).toISOString().slice(11, 16);
}

/** Writes a time the way the board names it: 1 Mar 16:45. */
export function formatTime(time: number): string {
  return `${formatDay(time)} ${formatClock(time)}`;
}

/** Writes a time the way the planner enters it: 2027-03-01 16:45. */
export function toFieldText(time: number): string {
  return new Date(time).toISOString().slice(0, 16).replace('T', ' ');
}

/** Reads what the planner entered, or gives null when it is not a real time in the format of `toFieldText`. */
export function fromFieldText(text: string): number | null {
  const entered = text.trim();
  const time = minutePattern.test(entered) ? Date.parse(`${entered.replace(' ', 'T')}:00Z`) : NaN;
  return !Number.isNaN(time) && toFieldText(time) === entered ? time : null;
}

/** Reads a time from the address, or gives null when there is none that can be read. */
export function fromAddress(text: string | undefined): number | null {
  const time = Date.parse(text ?? '');
  return Number.isNaN(time) ? null : time;
}
