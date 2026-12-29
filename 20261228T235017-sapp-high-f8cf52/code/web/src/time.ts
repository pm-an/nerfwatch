export const MINUTE = 60_000;
export const HOUR = 60 * MINUTE;
export const DAY = 24 * HOUR;
export const PERIOD = 48 * HOUR;

// The API takes years 1 to 9999, so a period has to start early enough to end in them.
const FIRST_START = Date.parse('0001-01-01T00:00:00Z');
const LAST_START = Date.parse('9999-12-29T00:00:00Z');

const month = new Intl.DateTimeFormat('en-US', { month: 'short', timeZone: 'UTC' });

export const toIso = (time: number) => new Date(time).toISOString();

export const clampStart = (time: number) => Math.min(Math.max(time, FIRST_START), LAST_START);

export const midnightBefore = (time: number) => Math.floor(time / DAY) * DAY;

export const formatClock = (time: number) => toIso(time).slice(11, 16);

export const formatDay = (time: number) => `${String(new Date(time).getUTCDate())} ${month.format(time)}`;

export const formatMoment = (time: number) => `${formatDay(time)} ${formatClock(time)}`;

/** The end of a period, with its day only when that differs from the start. */
export const formatEnd = (start: number, end: number) =>
  formatDay(start) === formatDay(end) ? formatClock(end) : formatMoment(end);

export const toInputValue = (time: number) => toIso(time).slice(0, 16).replace('T', ' ');

/** The time written as `2027-03-01 16:45`, or undefined for anything else. */
export function parseInputValue(text: string): number | undefined {
  if (!/^\d{4}-\d{2}-\d{2} \d{2}:\d{2}$/.test(text)) {
    return undefined;
  }
  const time = Date.parse(`${text.replace(' ', 'T')}:00Z`);
  // A day such as 30 February is accepted by the parser and moved to March.
  return Number.isNaN(time) || toInputValue(time) !== text ? undefined : time;
}
