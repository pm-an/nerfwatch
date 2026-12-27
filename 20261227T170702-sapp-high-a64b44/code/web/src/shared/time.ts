export const MINUTE = 60_000;
export const HOUR = 60 * MINUTE;
export const DAY = 24 * HOUR;

export const PERIOD_HOURS = 48;

/** The last moment that the API can name. */
const END_OF_CALENDAR = Date.parse('9999-12-31T23:59:59.999Z');

/** A stretch of time in milliseconds. The start belongs to it, the end does not. */
export interface Period {
  from: number;
  to: number;
}

const monthFormat = new Intl.DateTimeFormat('en-US', { month: 'short', timeZone: 'UTC' });

const WRITTEN_TIME = /^(\d{4}-\d{2}-\d{2}) (\d{2}:\d{2})$/;

export const periodFrom = (start: number): Period => ({ from: start, to: Math.min(start + PERIOD_HOURS * HOUR, END_OF_CALENDAR) });

export const startOfDay = (time: number) => Math.floor(time / DAY) * DAY;

/** `1 Mar` */
export function formatDay(time: number) {
  const date = new Date(time);
  return `${String(date.getUTCDate())} ${monthFormat.format(date)}`;
}

/** `16:45` */
export const formatHour = (time: number) => new Date(time).toISOString().slice(-13, -8);

/** `1 Mar 16:45` */
export const formatTime = (time: number) => `${formatDay(time)} ${formatHour(time)}`;

/** `2027-03-01 16:45`, as the planner types it. */
export const writeTime = (time: number) => new Date(time).toISOString().slice(0, -8).replace('T', ' ');

/** Reads `2027-03-01 16:45`. Anything else, also a day that does not exist, is undefined. */
export function readTime(text: string): number | undefined {
  const [, day, hour] = WRITTEN_TIME.exec(text.trim()) ?? [];
  if (day === undefined || hour === undefined) {
    return undefined;
  }
  const time = Date.parse(`${day}T${hour}Z`);
  return Number.isNaN(time) || writeTime(time) !== `${day} ${hour}` ? undefined : time;
}
