export const MINUTE = 60_000;
export const HOUR = 60 * MINUTE;
export const DAY = 24 * HOUR;
export const PERIOD = 2 * DAY;

const monthName = new Intl.DateTimeFormat('en-US', { month: 'short', timeZone: 'UTC' });

export const toIso = (moment: number): string => new Date(moment).toISOString();

/** Reads an ISO time; one without an offset is UTC, not the time of the browser. */
export function parseIso(text: string): number | null {
  const local = text.includes('T') && !/(z|[+-]\d\d:?\d\d)$/i.test(text);
  const moment = Date.parse(local ? `${text}Z` : text);
  return Number.isNaN(moment) ? null : moment;
}

export const startOfDay = (moment: number): number => Math.floor(moment / DAY) * DAY;

export const formatClock = (moment: number): string => toIso(moment).slice(11, 16);

export const formatDay = (moment: number): string => `${String(new Date(moment).getUTCDate())} ${monthName.format(moment)}`;

export const formatMoment = (moment: number): string => `${formatDay(moment)} ${formatClock(moment)}`;

/** The ISO time for text such as `2027-03-01 16:45`, or null when it is not written like that. */
export function parseField(text: string): string | null {
  const parts = /^(\d{4}-\d{2}-\d{2}) (\d{2}:\d{2})$/.exec(text.trim());
  if (!parts) {
    return null;
  }

  const written = `${parts[1] ?? ''}T${parts[2] ?? ''}`;
  const moment = Date.parse(`${written}:00Z`);
  // A date such as 30 February is silently moved on by the parser, so it must read back the same.
  return !Number.isNaN(moment) && toIso(moment).startsWith(written) ? toIso(moment) : null;
}
