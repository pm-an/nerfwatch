import { clampStart, parseIso, toIso } from './shared/time';

/** What the address says: the start of the period and the chosen call. */
export interface BoardSearch {
  from?: number;
  call?: string;
}

export function readSearch(search: Record<string, unknown>): BoardSearch {
  const from = typeof search.from === 'string' ? parseIso(search.from) : search.from;
  return {
    ...(typeof from === 'number' ? { from: clampStart(from) } : {}),
    ...(typeof search.call === 'string' && search.call !== '' ? { call: search.call } : {}),
  };
}

/** Keeps the address readable: plain texts instead of the JSON that the router writes by default. */
export const parseSearch = (query: string): Record<string, unknown> => Object.fromEntries(new URLSearchParams(query));

export function stringifySearch(search: Record<string, unknown>): string {
  const { from, call } = readSearch(search);
  const query = new URLSearchParams({ ...(from === undefined ? {} : { from: toIso(from) }), ...(call === undefined ? {} : { call }) }).toString();
  return query && `?${query}`;
}
