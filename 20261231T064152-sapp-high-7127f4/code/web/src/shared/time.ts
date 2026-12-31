export const VISIBLE_HOURS = 48;

const HOUR = 3_600_000;
const DAY = 24 * HOUR;
const months = new Intl.DateTimeFormat('en-US', { month: 'short', timeZone: 'UTC' });

export function hoursAfter(moment: Date, hours: number): Date {
  return new Date(moment.getTime() + hours * HOUR);
}

export function hoursBetween(from: Date, to: Date): number {
  return (to.getTime() - from.getTime()) / HOUR;
}

export function startOfDay(moment: Date): Date {
  return new Date(Math.floor(moment.getTime() / DAY) * DAY);
}

/** ISO time in UTC without milliseconds, as the address and the API have it. */
export function toIso(moment: Date): string {
  return moment.toISOString().replace('.000Z', 'Z');
}

/** Reads an ISO time. A time without an offset is UTC, like every time on the board. */
export function parseIso(text: string): Date | undefined {
  const hasOffset = !text.includes('T') || /(Z|[+-]\d{2}:?\d{2})$/.test(text);
  const moment = new Date(hasOffset ? text : `${text}Z`);
  return Number.isNaN(moment.getTime()) ? undefined : moment;
}

export function formatDay(moment: Date): string {
  return `${String(moment.getUTCDate())} ${months.format(moment)}`;
}

export function formatClock(moment: Date): string {
  return moment.toISOString().slice(11, 16);
}

/** For example `1 Mar 16:45`. */
export function formatMoment(moment: Date): string {
  return `${formatDay(moment)} ${formatClock(moment)}`;
}

/** The format of the arrival field, for example `2027-03-01 16:45`. */
export function toFieldText(moment: Date): string {
  return moment.toISOString().slice(0, 16).replace('T', ' ');
}

export function parseFieldText(text: string): Date | undefined {
  const trimmed = text.trim();
  if (!/^\d{4}-\d{2}-\d{2} \d{2}:\d{2}$/.test(trimmed)) {
    return undefined;
  }
  const moment = new Date(`${trimmed.replace(' ', 'T')}Z`);
  // The engine turns 30 February into 2 March instead of refusing it.
  return !Number.isNaN(moment.getTime()) && toFieldText(moment) === trimmed ? moment : undefined;
}
