/** Every time on the page is UTC. A moment is kept as milliseconds since 1970. */

const MINUTE = 60_000;
export const HOUR = 60 * MINUTE;
export const DAY = 24 * HOUR;

/** The first and last period the API can answer for. */
const EARLIEST = Date.parse('0001-01-01T00:00:00Z');
const LATEST = Date.parse('9999-12-29T00:00:00Z');

const ISO_TIME = /^\d{4}-\d{2}-\d{2}(T\d{2}:\d{2}(:\d{2}(\.\d+)?)?(Z|[+-]\d{2}:\d{2})?)?$/;
const TYPED_TIME = /^(\d{4}-\d{2}-\d{2}) (\d{2}:\d{2})$/;

const monthName = new Intl.DateTimeFormat('en-US', { month: 'short', timeZone: 'UTC' });

export const toIso = (moment: number) => new Date(moment).toISOString().replace('.000Z', 'Z');

export const startOfDay = (moment: number) => Math.floor(moment / DAY) * DAY;

export const withinCalendar = (moment: number) => Math.min(Math.max(moment, EARLIEST), LATEST);

/** Reads an ISO time. Without an offset it is UTC. */
export function parseIso(text: string): number | null {
  const match = ISO_TIME.exec(text);
  if (!match) {
    return null;
  }
  const moment = Date.parse(match[1] && !match[4] ? `${text}Z` : text);
  return Number.isNaN(moment) ? null : moment;
}

/** Reads what a planner types, such as `2027-03-01 16:45`. A day that does not exist is refused. */
export function parseTyped(text: string): number | null {
  const match = TYPED_TIME.exec(text.trim());
  if (!match) {
    return null;
  }
  const moment = Date.parse(`${match[1] ?? ''}T${match[2] ?? ''}:00Z`);
  return !Number.isNaN(moment) && formatTyped(moment) === text.trim() ? moment : null;
}

export const formatTyped = (moment: number) => new Date(moment).toISOString().slice(0, 16).replace('T', ' ');

export const formatClock = (moment: number) => new Date(moment).toISOString().slice(-13, -8);

export const formatDay = (moment: number) => `${String(new Date(moment).getUTCDate())} ${monthName.format(moment)}`;

/** `1 Mar 16:45` */
export const formatMoment = (moment: number) => `${formatDay(moment)} ${formatClock(moment)}`;
