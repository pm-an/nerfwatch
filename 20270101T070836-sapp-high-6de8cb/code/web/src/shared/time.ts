import { i18next } from '../i18n';

export const MINUTE = 60_000;
export const HOUR = 60 * MINUTE;
export const DAY = 24 * HOUR;

/** A span of time in epoch milliseconds that includes its start and excludes its end. */
export interface Period {
  from: number;
  to: number;
}

export const overlaps = (first: Period, second: Period): boolean => first.from < second.to && second.from < first.to;

export const startOfDay = (time: number): number => Math.floor(time / DAY) * DAY;

export const toIso = (time: number): string => new Date(time).toISOString().replace('.000Z', 'Z');

const twoDigits = (value: number): string => String(value).padStart(2, '0');

export function formatClock(time: number): string {
  const date = new Date(time);
  return `${twoDigits(date.getUTCHours())}:${twoDigits(date.getUTCMinutes())}`;
}

export function formatDate(time: number): string {
  const date = new Date(time);
  return i18next.t('time.date', { day: date.getUTCDate(), month: i18next.t(`time.month.${String(date.getUTCMonth() + 1)}`) });
}

/** Written as 1 Mar 16:45. */
export const formatTime = (time: number): string =>
  i18next.t('time.dateTime', { date: formatDate(time), clock: formatClock(time) });

export function formatDuration(totalMinutes: number): string {
  const hours = Math.floor(totalMinutes / 60);
  const minutes = totalMinutes % 60;
  if (hours === 0) {
    return i18next.t('time.minutes', { minutes });
  }
  return minutes === 0 ? i18next.t('time.hours', { hours }) : i18next.t('time.hoursMinutes', { hours, minutes });
}

const typedFormat = /^(\d{4})-(\d{2})-(\d{2}) (\d{2}):(\d{2})$/;

/** Reads 2027-03-01 16:45 as UTC. Undefined for another format or a day that does not exist. */
export function parseTypedTime(text: string): number | undefined {
  const match = typedFormat.exec(text.trim());
  if (!match) {
    return undefined;
  }
  const iso = `${text.trim().replace(' ', 'T')}:00.000Z`;
  const time = Date.parse(iso);
  return Number.isNaN(time) || new Date(time).toISOString() !== iso ? undefined : time;
}
