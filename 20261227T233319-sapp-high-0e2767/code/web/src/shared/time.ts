export const periodHours = 48;

const msPerMinute = 60_000;
const msPerHour = 60 * msPerMinute;
const arrivalFormat = /^\d{4}-\d{2}-\d{2} \d{2}:\d{2}$/;
const monthName = new Intl.DateTimeFormat('en-US', { month: 'short', timeZone: 'UTC' });

/** A stretch of time in milliseconds, without its end. */
export interface Span {
  from: number;
  to: number;
}

export function spanOf(from: string, hours: number): Span {
  const start = Date.parse(from);
  return { from: start, to: start + hours * msPerHour };
}

export function overlaps(first: Span, second: Span) {
  return Math.max(first.from, second.from) < Math.min(first.to, second.to);
}

export function minutes(count: number) {
  return count * msPerMinute;
}

export function addHours(time: string, hours: number) {
  return new Date(Date.parse(time) + hours * msPerHour).toISOString();
}

/** The first midnight at or before the earliest of the times, or before now when there are none. */
export function defaultStart(times: readonly string[]) {
  const earliest = times.length > 0 ? Math.min(...times.map((time) => Date.parse(time))) : Date.now();
  return new Date(new Date(earliest).setUTCHours(0, 0, 0, 0)).toISOString();
}

export function formatDay(time: number) {
  const date = new Date(time);
  return `${String(date.getUTCDate())} ${monthName.format(date)}`;
}

export function formatClock(time: number) {
  return new Date(time).toISOString().slice(-13, -8);
}

/** Writes a time as 1 Mar 16:45. */
export function formatMoment(time: string | number) {
  const value = new Date(time).getTime();
  return `${formatDay(value)} ${formatClock(value)}`;
}

/** Reads 2027-03-01 16:45 as a time in UTC, or gives null when the text is anything else. */
export function parseArrival(text: string) {
  if (!arrivalFormat.test(text)) {
    return null;
  }
  const iso = `${text.replace(' ', 'T')}:00.000Z`;
  const time = new Date(iso);

  // Some engines read 31 February as a day in March.
  return Number.isNaN(time.getTime()) || time.toISOString() !== iso ? null : iso;
}
