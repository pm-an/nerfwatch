export const MINUTE = 60_000;
export const HOUR = 60 * MINUTE;
export const DAY = 24 * HOUR;

const ISO_TIME = /^\d{4}-\d{2}-\d{2}(T\d{2}:\d{2}(:\d{2}(\.\d+)?)?(Z|[+-]\d{2}:\d{2})?)?$/;
const ENTERED_TIME = /^(\d{4}-\d{2}-\d{2}) (\d{2}:\d{2})$/;

const momentParts = new Intl.DateTimeFormat('en-US', {
  timeZone: 'UTC',
  day: 'numeric',
  month: 'short',
  hour: '2-digit',
  minute: '2-digit',
  hourCycle: 'h23',
});

function partsOf(at: number): Record<string, string> {
  return Object.fromEntries(momentParts.formatToParts(at).map(({ type, value }) => [type, value]));
}

/** 1 Mar */
export function formatDay(at: number): string {
  const { day, month } = partsOf(at);
  return `${day ?? ''} ${month ?? ''}`;
}

/** 16:45 */
export function formatClock(at: number): string {
  const { hour, minute } = partsOf(at);
  return `${hour ?? ''}:${minute ?? ''}`;
}

/** 1 Mar 16:45 */
export function formatMoment(at: number): string {
  return `${formatDay(at)} ${formatClock(at)}`;
}

export function toIso(at: number): string {
  return new Date(at).toISOString();
}

/** Reads an ISO time from an address, where a plus sign may have become a space. Without an offset it is UTC. */
export function parseIso(text: string): number | undefined {
  const time = text.replace(' ', '+');
  const match = ISO_TIME.exec(time);
  if (!match) {
    return undefined;
  }
  const at = Date.parse(match[1] !== undefined && match[4] === undefined ? `${time}Z` : time);
  return Number.isNaN(at) ? undefined : at;
}

/** 2027-03-01 16:45, the way a planner enters a time */
export function formatEntry(at: number): string {
  return toIso(at).slice(0, 16).replace('T', ' ');
}

export function parseEntry(text: string): number | undefined {
  const match = ENTERED_TIME.exec(text.trim());
  if (!match) {
    return undefined;
  }
  const at = Date.parse(`${match[1] ?? ''}T${match[2] ?? ''}Z`);
  // Date.parse rolls 30 February over to March, which the planner did not mean.
  return Number.isNaN(at) || formatEntry(at) !== text.trim() ? undefined : at;
}
