const parts = new Intl.DateTimeFormat('en-US', {
  timeZone: 'UTC',
  day: 'numeric',
  month: 'short',
  hour: '2-digit',
  minute: '2-digit',
  hourCycle: 'h23',
});

/** A moment in UTC, written as "1 Mar 16:45". */
export function formatMoment(at: number | string): string {
  const values = new Map(parts.formatToParts(new Date(at)).map((part) => [part.type, part.value]));
  const value = (type: Intl.DateTimeFormatPartTypes) => values.get(type) ?? '';
  return `${value('day')} ${value('month')} ${value('hour')}:${value('minute')}`;
}

/** A moment as the planner types it: "2027-03-01 16:45". */
export function toFieldValue(at: string): string {
  return new Date(at).toISOString().slice(0, 16).replace('T', ' ');
}

/** The typed moment as an ISO time, or undefined when it is not one. */
export function parseFieldValue(value: string): string | undefined {
  const typed = value.trim();
  if (!/^\d{4}-\d{2}-\d{2} \d{2}:\d{2}$/.test(typed)) {
    return undefined;
  }
  const iso = `${typed.replace(' ', 'T')}:00.000Z`;
  const at = Date.parse(iso);
  // A day that does not exist, such as 30 February, would otherwise roll over.
  return !Number.isNaN(at) && new Date(at).toISOString() === iso ? iso : undefined;
}
