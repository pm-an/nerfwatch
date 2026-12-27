export const MINUTE = 60_000;
export const HOUR = 60 * MINUTE;
export const DAY = 24 * HOUR;

const FIRST_YEAR = 1;
const LAST_YEAR = 9999;

const dayAndMonth = new Intl.DateTimeFormat('en-US', { day: 'numeric', month: 'short', timeZone: 'UTC' });
const hourAndMinute = new Intl.DateTimeFormat('en-GB', { hour: '2-digit', minute: '2-digit', hourCycle: 'h23', timeZone: 'UTC' });

/** `1 Mar` */
export function formatDay(time: number): string {
  const parts = dayAndMonth.formatToParts(time);
  const part = (type: 'day' | 'month') => parts.find((candidate) => candidate.type === type)?.value ?? '';
  return `${part('day')} ${part('month')}`;
}

/** `16:45` */
export function formatClock(time: number): string {
  return hourAndMinute.format(time);
}

/** `1 Mar 16:45` */
export function formatMoment(time: number): string {
  return `${formatDay(time)} ${formatClock(time)}`;
}

/** `1 Mar 16:45` for the start and, on the same day, only the clock for the end. */
export function formatSpanEnds(from: number, to: number): { from: string; to: string } {
  return { from: formatMoment(from), to: midnightBefore(from) === midnightBefore(to) ? formatClock(to) : formatMoment(to) };
}

/** Reads `2027-03-01 16:45` as UTC. Gives null for any other format and for days that do not exist. */
export function parseArrival(text: string): string | null {
  const match = /^(\d{4}-\d{2}-\d{2}) (\d{2}:\d{2})$/.exec(text.trim());
  if (!match) {
    return null;
  }
  const minute = `${match[1] ?? ''}T${match[2] ?? ''}`;
  const time = Date.parse(`${minute}Z`);
  return !Number.isNaN(time) && new Date(time).toISOString().startsWith(minute) ? `${minute}:00Z` : null;
}

export function midnightBefore(time: number): number {
  return Math.floor(time / DAY) * DAY;
}

/** Reads the start of a period from an address. Gives null when it is no time, or one the harbour has no calendar for. */
export function parsePeriodStart(text: string | undefined): number | null {
  const time = text === undefined ? NaN : Date.parse(text);
  const year = new Date(time).getUTCFullYear();
  return year > FIRST_YEAR && year < LAST_YEAR ? time : null;
}
