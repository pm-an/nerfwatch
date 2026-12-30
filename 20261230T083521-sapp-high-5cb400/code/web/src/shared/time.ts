export const MINUTE = 60_000;
export const HOUR = 60 * MINUTE;
export const DAY = 24 * HOUR;

const month = new Intl.DateTimeFormat('en-US', { month: 'short', timeZone: 'UTC' });

const two = (value: number) => String(value).padStart(2, '0');

export function formatDay(at: number | string): string {
  const date = new Date(at);
  return `${String(date.getUTCDate())} ${month.format(date)}`;
}

export function formatClock(at: number | string): string {
  const date = new Date(at);
  return `${two(date.getUTCHours())}:${two(date.getUTCMinutes())}`;
}

/** Such as `1 Mar 16:45`, always UTC. */
export function formatTime(at: number | string): string {
  return `${formatDay(at)} ${formatClock(at)}`;
}

/** An ISO time; one without an offset is read as UTC. Null when it is not a time. */
export function parseIsoTime(text: string | undefined): number | null {
  if (text === undefined) {
    return null;
  }

  const hasOffset = /(Z|[+-]\d{2}:?\d{2})$/i.test(text) || !text.includes('T');
  const time = Date.parse(hasOffset ? text : `${text}Z`);
  return Number.isNaN(time) ? null : time;
}

/** What a planner types, such as `2027-03-01 16:45`. Null for another format or a day that does not exist. */
export function parseTypedTime(text: string): number | null {
  const match = /^(\d{4}-\d{2}-\d{2}) (\d{2}:\d{2})$/.exec(text.trim());
  if (!match) {
    return null;
  }

  const iso = `${String(match[1])}T${String(match[2])}:00.000Z`;
  const time = Date.parse(iso);
  return !Number.isNaN(time) && new Date(time).toISOString() === iso ? time : null;
}

export function startOfDay(at: number): number {
  return Math.floor(at / DAY) * DAY;
}

/** A length of stay in hours, to one decimal. */
export function hoursOf(minutes: number): number {
  return Math.round(minutes / 6) / 10;
}
