export const minute = 60_000;
export const hour = 60 * minute;
export const day = 24 * hour;

const months = new Intl.DateTimeFormat('en-US', { month: 'short', timeZone: 'UTC' });

/** Chart time such as `1 Mar 16:45`, always in UTC. */
export function formatMoment(time: number | string): string {
  const date = new Date(time);
  return `${formatDay(time)} ${date.toISOString().slice(11, 16)}`;
}

export function formatDay(time: number | string): string {
  const date = new Date(time);
  return `${String(date.getUTCDate())} ${months.format(date)}`;
}

/** Form time such as `2027-03-01 16:45`. */
export function formatInput(time: string): string {
  return new Date(time).toISOString().slice(0, 16).replace('T', ' ');
}

/** Turns form time into ISO time, or null when it is not a real moment in that format. */
export function parseInput(text: string): string | null {
  const match = /^(\d{4}-\d{2}-\d{2}) (\d{2}:\d{2})$/.exec(text.trim());
  if (!match) {
    return null;
  }
  const iso = `${match[1] ?? ''}T${match[2] ?? ''}:00Z`;
  const time = Date.parse(iso);
  return !Number.isNaN(time) && formatInput(iso) === text.trim() ? iso : null;
}

export function startOfDay(time: number): number {
  return Math.floor(time / day) * day;
}
