import type { TFunction } from 'i18next';

export const MINUTE = 60_000;
export const HOUR = 60 * MINUTE;
export const DAY = 24 * HOUR;

/** The earliest and latest start of a period the API can still be asked about. */
const FIRST = Date.parse('0001-01-01T00:00:00Z');
const LAST = Date.parse('9999-12-29T00:00:00Z');

export const clampStart = (moment: number) => Math.min(LAST, Math.max(FIRST, moment));

export const startOfDay = (moment: number) => clampStart(Math.floor(moment / DAY) * DAY);

export const toIso = (moment: number) => new Date(moment).toISOString();

/** A moment from the URL; without an offset it is UTC. */
export function parseIso(text: string | undefined): number | undefined {
  if (!text || !/^\d{4}-\d{2}-\d{2}(T[\d:.]+(Z|[+-]\d{2}:\d{2})?)?$/.test(text)) {
    return undefined;
  }

  const zoned = /T[\d:.]+$/.test(text) ? `${text}Z` : text;
  const moment = Date.parse(zoned);
  return Number.isNaN(moment) ? undefined : clampStart(moment);
}

/** Reads `2027-03-01 16:45` as UTC and refuses anything else, such as 30 February. */
export function parseArrival(text: string): string | undefined {
  const match = /^(\d{4}-\d{2}-\d{2}) (\d{2}:\d{2})$/.exec(text.trim());
  if (!match) {
    return undefined;
  }

  const wanted = `${match[1] ?? ''}T${match[2] ?? ''}`;
  const moment = Date.parse(`${wanted}Z`);
  return !Number.isNaN(moment) && toIso(moment).startsWith(wanted) ? `${wanted}:00Z` : undefined;
}

/** A moment as `1 Mar 16:45`, in UTC. */
export function formatStamp(t: TFunction, moment: number | string): string {
  const date = new Date(moment);
  const clock = date.toISOString().slice(11, 16);
  return `${String(date.getUTCDate())} ${t(`month.${String(date.getUTCMonth() + 1)}`)} ${clock}`;
}
