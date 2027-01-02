export const minute = 60_000;
export const hour = 60 * minute;
export const day = 24 * hour;

export interface Span {
  from: number;
  to: number;
}

const periodLength = 2 * day;
const firstMoment = Date.parse('0001-01-01T00:00:00Z');
const lastMoment = Date.parse('9999-12-31T00:00:00Z');
const monthName = new Intl.DateTimeFormat('en-US', { month: 'short', timeZone: 'UTC' });
const arrivalPattern = /^\d{4}-\d{2}-\d{2} \d{2}:\d{2}$/;
const offsetPattern = /(Z|[+-]\d{2}:?\d{2})$/i;

const twoDigits = (value: number) => value.toString().padStart(2, '0');

export const toIso = (at: number) => new Date(at).toISOString().replace('.000Z', 'Z');

export const midnightBefore = (at: number) => Math.floor(at / day) * day;

export const periodEnd = (start: number) => start + periodLength;

/** Keeps the whole period between the first and the last moment that the API can name. */
export const clampStart = (start: number) => Math.min(Math.max(start, firstMoment), lastMoment - periodLength);

/** Reads an ISO time. A time without an offset is UTC. */
export function parseIso(text: string): number | undefined {
  const at = Date.parse(text.includes('T') && !offsetPattern.test(text) ? `${text}Z` : text);
  return Number.isNaN(at) ? undefined : at;
}

/** Reads `2027-03-01 16:45` as UTC. Dates that do not exist, such as 30 February, are refused. */
export function parseArrival(text: string): string | undefined {
  const trimmed = text.trim();
  const iso = `${trimmed.replace(' ', 'T')}:00Z`;
  const at = Date.parse(iso);
  return arrivalPattern.test(trimmed) && !Number.isNaN(at) && toIso(at) === iso ? iso : undefined;
}

export function formatDate(at: number): string {
  const date = new Date(at);
  return `${date.getUTCDate().toString()} ${monthName.format(date)}`;
}

export function formatClock(at: number): string {
  const date = new Date(at);
  return `${twoDigits(date.getUTCHours())}:${twoDigits(date.getUTCMinutes())}`;
}

/** Writes a moment as `1 Mar 16:45`. */
export const formatMoment = (at: number) => `${formatDate(at)} ${formatClock(at)}`;

export const overlaps = (left: Span, right: Span) => Math.max(left.from, right.from) < Math.min(left.to, right.to);
