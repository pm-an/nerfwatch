export const minute = 60_000;
export const hour = 60 * minute;
export const day = 24 * hour;
export const periodHours = 48;

// The API knows the years 1 to 9999, and a call may ask for any of them.
const firstStart = Date.parse('0001-01-01T00:00:00Z');
const lastStart = Date.parse('9999-12-29T00:00:00Z');

const parts = new Intl.DateTimeFormat('en-US', {
  timeZone: 'UTC',
  day: 'numeric',
  month: 'short',
  year: 'numeric',
  hour: '2-digit',
  minute: '2-digit',
  hourCycle: 'h23',
});

function split(time: number) {
  const values = Object.fromEntries(parts.formatToParts(time).map((part) => [part.type, part.value]));
  return { date: `${values.day ?? ''} ${values.month ?? ''}`, year: values.year ?? '', clock: `${values.hour ?? ''}:${values.minute ?? ''}` };
}

/** `1 Mar 16:45` */
export const formatTime = (time: number): string => `${split(time).date} ${split(time).clock}`;

/** `16:45` */
export const formatClock = (time: number): string => split(time).clock;

/** `1 Mar 2027` */
export const formatDate = (time: number): string => `${split(time).date} ${split(time).year}`;

export const toIso = (time: number): string => new Date(time).toISOString().replace('.000Z', 'Z');

/** `2027-03-01 16:45`, as the planner types it. */
export const formatEntry = (time: number): string => toIso(time).slice(0, 16).replace('T', ' ');

export function parseEntry(text: string): number | null {
  const entry = text.trim();
  const time = /^\d{4}-\d{2}-\d{2} \d{2}:\d{2}$/.test(entry) ? Date.parse(`${entry.replace(' ', 'T')}:00Z`) : NaN;
  // Date.parse turns 30 February into 2 March. Only a time that reads the same again was a real one.
  return !Number.isNaN(time) && formatEntry(time) === entry ? time : null;
}

export const startOfDay = (time: number): number => Math.floor(time / day) * day;

export const clampStart = (time: number): number => Math.min(Math.max(time, firstStart), lastStart);

export const periodEnd = (from: number): number => from + periodHours * hour;

/** Reads the start of the period from a link. A plus sign that was not escaped arrives as a space. */
export function parseStart(text: string | undefined): number | undefined {
  const time = Date.parse(text?.replace(' ', '+') ?? '');
  return Number.isNaN(time) ? undefined : clampStart(time);
}
