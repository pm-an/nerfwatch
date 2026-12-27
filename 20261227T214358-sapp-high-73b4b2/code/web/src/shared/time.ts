export const MINUTE = 60_000;
export const HOUR = 60 * MINUTE;
export const DAY = 24 * HOUR;

const month = new Intl.DateTimeFormat('en-US', { month: 'short', timeZone: 'UTC' });
const inputFormat = /^\d{4}-\d{2}-\d{2} \d{2}:\d{2}$/;

/** `16:45`, in UTC. */
export const formatClock = (at: number) => new Date(at).toISOString().slice(11, 16);

/** `1 Mar`, in UTC. */
export const formatDay = (at: number) => `${String(new Date(at).getUTCDate())} ${month.format(at)}`;

/** `1 Mar 16:45`, in UTC. */
export const formatShort = (at: number) => `${formatDay(at)} ${formatClock(at)}`;

/** `2027-03-01 16:45`, the form the arrival field takes. */
export const formatInput = (at: number) => new Date(at).toISOString().slice(0, 16).replace('T', ' ');

export function parseInput(text: string): number | undefined {
  const trimmed = text.trim();
  if (!inputFormat.test(trimmed)) {
    return undefined;
  }

  const at = Date.parse(`${trimmed.replace(' ', 'T')}Z`);
  // Date accepts the 30th of February and moves it; the round trip finds that out.
  return Number.isNaN(at) || formatInput(at) !== trimmed ? undefined : at;
}
