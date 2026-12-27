export const minute = 60_000;
export const hour = 60 * minute;
export const day = 24 * hour;
const periodLength = 2 * day;

/** The visible stretch of time, in milliseconds since 1970. It includes its start and excludes its end. */
export interface Period {
  from: number;
  to: number;
}

export const periodFrom = (from: number): Period => ({ from, to: from + periodLength });

export const midnight = (time: number) => Math.floor(time / day) * day;

const calendar = new Intl.DateTimeFormat('en-US', { day: 'numeric', month: 'short', timeZone: 'UTC' });

export const formatDay = (time: number) => {
  const parts = calendar.formatToParts(time);
  const part = (type: Intl.DateTimeFormatPartTypes) => parts.find((entry) => entry.type === type)?.value ?? '';
  return `${part('day')} ${part('month')}`;
};

export const formatClock = (time: number) => new Date(time).toISOString().slice(11, 16);

/** A moment as the board writes it, for example `1 Mar 16:45`. */
export const formatMoment = (time: number | string) => {
  const moment = new Date(time).getTime();
  return `${formatDay(moment)} ${formatClock(moment)}`;
};

/** Reads `2027-03-01 16:45` as UTC. Anything else, such as a day that does not exist, is undefined. */
export const parseArrival = (text: string): string | undefined => {
  const match = /^(\d{4}-\d{2}-\d{2}) (\d{2}:\d{2})$/.exec(text.trim());
  if (!match) {
    return undefined;
  }
  const iso = `${String(match[1])}T${String(match[2])}:00.000Z`;
  const time = Date.parse(iso);
  return Number.isNaN(time) || new Date(time).toISOString() !== iso ? undefined : iso;
};

/** Reads the start of a period from the address. A time without an offset is UTC. */
export const parseStart = (text: string | undefined): number | undefined => {
  if (!text || !/^\d{4}-\d{2}-\d{2}(T[\d:.]+(Z|[+-]\d{2}:\d{2})?)?$/.test(text)) {
    return undefined;
  }
  const withOffset = text.length > 10 && !/(Z|[+-]\d{2}:\d{2})$/.test(text) ? `${text}Z` : text;
  const time = Date.parse(withOffset);
  // The server's calendar ends with the year 9999.
  return Number.isNaN(time) || new Date(time).getUTCFullYear() > 9998 ? undefined : time;
};
