export const minuteMs = 60_000;
export const hourMs = 60 * minuteMs;
export const dayMs = 24 * hourMs;

const month = new Intl.DateTimeFormat('en-US', { month: 'short', timeZone: 'UTC' });

/** `1 Mar` in UTC. */
export function formatDay(time: number): string {
  return `${new Date(time).getUTCDate().toString()} ${month.format(time)}`;
}

/** `16:45` in UTC. */
export function formatClock(time: number): string {
  return new Date(time).toISOString().slice(-13, -8);
}

/** `1 Mar 16:45` in UTC. */
export function formatMoment(time: number): string {
  return `${formatDay(time)} ${formatClock(time)}`;
}

/** `2027-03-01 16:45` in UTC, the way a planner types it. */
export function formatTyped(time: number): string {
  return new Date(time).toISOString().slice(0, -8).replace('T', ' ');
}

/** The time that was typed as `2027-03-01 16:45`, or undefined when it is anything else or not in the calendar. */
export function parseTyped(text: string): number | undefined {
  const typed = text.trim();
  if (!/^\d{4}-\d{2}-\d{2} \d{2}:\d{2}$/.test(typed)) {
    return undefined;
  }
  const time = Date.parse(`${typed.replace(' ', 'T')}:00Z`);
  return Number.isNaN(time) || formatTyped(time) !== typed ? undefined : time;
}

/** Reads an ISO time. One without an offset is in UTC, like every time on the board. */
export function parseIso(text: string): number | undefined {
  const hasClock = text.includes('T');
  const hasOffset = /(?:Z|[+-]\d{2}:?\d{2})$/i.test(text);
  const time = Date.parse(hasClock && !hasOffset ? `${text}Z` : text);
  return Number.isNaN(time) ? undefined : time;
}

export function toIso(time: number): string {
  return new Date(time).toISOString();
}
