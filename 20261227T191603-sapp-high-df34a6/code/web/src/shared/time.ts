export const MINUTE = 60_000;
export const HOUR = 60 * MINUTE;
export const DAY = 24 * HOUR;

const months = ['Jan', 'Feb', 'Mar', 'Apr', 'May', 'Jun', 'Jul', 'Aug', 'Sep', 'Oct', 'Nov', 'Dec'] as const;

/** The API knows the years 1 to 9999. A period has to begin and end in them. */
const FIRST_START = Date.parse('0001-01-01T00:00:00Z');
const LAST_START = Date.parse('9999-12-29T00:00:00Z');

export interface Period {
  from: number;
  to: number;
}

export function overlaps(one: Period, other: Period): boolean {
  return Math.max(one.from, other.from) < Math.min(one.to, other.to);
}

export function midnightBefore(time: number): number {
  return Math.floor(time / DAY) * DAY;
}

export function toIso(time: number): string {
  return new Date(time).toISOString();
}

export function clampStart(time: number): number {
  return Math.min(LAST_START, Math.max(FIRST_START, time));
}

/** The moment of an ISO text, or null when it is none. */
export function readIso(text: string | undefined): number | null {
  const time = text === undefined || !/^\d{4}-\d{2}-\d{2}/.test(text) ? NaN : Date.parse(text);
  return Number.isNaN(time) ? null : time;
}

export function clockText(time: number): string {
  return toIso(time).slice(11, 16);
}

export function dayText(time: number): string {
  const date = new Date(time);
  return `${String(date.getUTCDate())} ${months[date.getUTCMonth()] ?? ''}`;
}

/** `1 Mar 16:45` */
export function momentText(time: number | string): string {
  const moment = new Date(time).getTime();
  return `${dayText(moment)} ${clockText(moment)}`;
}

/** `2027-03-01 16:45`, the format of the arrival field. */
export function toFieldText(iso: string): string {
  return toIso(Date.parse(iso)).slice(0, 16).replace('T', ' ');
}

/** The ISO time of a text in the format of the arrival field, or null when the format or the date is wrong. */
export function readFieldText(text: string): string | null {
  const trimmed = text.trim();
  if (!/^\d{4}-\d{2}-\d{2} \d{2}:\d{2}$/.test(trimmed)) {
    return null;
  }
  const iso = `${trimmed.replace(' ', 'T')}:00.000Z`;
  const time = Date.parse(iso);
  // A date such as 30 February would silently move to March.
  return Number.isNaN(time) || toIso(time) !== iso ? null : iso;
}
