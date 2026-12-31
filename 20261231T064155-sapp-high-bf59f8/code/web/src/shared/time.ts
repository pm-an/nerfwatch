export const MINUTE = 60_000;
export const HOUR = 60 * MINUTE;
export const DAY = 24 * HOUR;
export const PERIOD = 2 * DAY;

const month = new Intl.DateTimeFormat('en-US', { month: 'short', timeZone: 'UTC' });
const pad = (value: number) => String(value).padStart(2, '0');

export const startOfDay = (moment: number) => moment - (((moment % DAY) + DAY) % DAY);

export const toIso = (moment: number) => new Date(moment).toISOString().replace('.000Z', 'Z');

export const formatDay = (moment: number) => `${String(new Date(moment).getUTCDate())} ${month.format(moment)}`;

export const formatClock = (moment: number) => {
  const date = new Date(moment);
  return `${pad(date.getUTCHours())}:${pad(date.getUTCMinutes())}`;
};

/** A moment as the board writes it: 1 Mar 16:45. */
export const formatMoment = (moment: number) => `${formatDay(moment)} ${formatClock(moment)}`;

/** Reads a UTC time typed as 2027-03-01 16:45, or null when it is not one. */
export function parseTyped(text: string): string | null {
  const parts = /^(\d{4}-\d{2}-\d{2}) (\d{2}:\d{2})$/.exec(text.trim());
  if (!parts) {
    return null;
  }

  const iso = `${String(parts[1])}T${String(parts[2])}:00Z`;
  const moment = Date.parse(iso);
  // The parser rolls 30 February over into March; reading it back shows that.
  return !Number.isNaN(moment) && toIso(moment) === iso ? iso : null;
}
