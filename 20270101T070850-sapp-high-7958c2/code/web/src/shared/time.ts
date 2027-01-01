export const MINUTE = 60_000;
export const HOUR = 60 * MINUTE;
export const DAY = 24 * HOUR;

export interface Period {
  from: number;
  to: number;
}

const dayAndMonth = new Intl.DateTimeFormat('en', { day: 'numeric', month: 'short', timeZone: 'UTC' });

/** `1 Mar` */
export function formatDay(time: number): string {
  const parts = dayAndMonth.formatToParts(time);
  const part = (type: 'day' | 'month') => parts.find((candidate) => candidate.type === type)?.value ?? '';
  return `${part('day')} ${part('month')}`;
}

/** `16:45` */
export const formatClock = (time: number) => new Date(time).toISOString().slice(-13, -8);

/** `1 Mar 16:45` */
export const formatMoment = (time: number) => `${formatDay(time)} ${formatClock(time)}`;

/** `2027-03-01 16:45`, as the planner types it. */
export const formatEntry = (time: number) => new Date(time).toISOString().slice(0, 16).replace('T', ' ');

/** The moment that the planner typed, or null when it is not one. */
export function parseEntry(text: string): number | null {
  const entry = text.trim();
  if (!/^\d{4}-\d{2}-\d{2} \d{2}:\d{2}$/.test(entry)) {
    return null;
  }
  const time = Date.parse(`${entry.replace(' ', 'T')}:00Z`);
  return Number.isNaN(time) || formatEntry(time) !== entry ? null : time;
}

export const startOfDay = (time: number) => Math.floor(time / DAY) * DAY;

export const overlaps = (a: Period, b: Period) => a.from < b.to && b.from < a.to;
