import { parseIso, toIso } from '../time/time';

/** The choices on the board that a link can carry. */
export interface BoardSearch {
  from?: string;
  call?: string;
}

export function readBoardSearch(search: Record<string, unknown>): BoardSearch {
  const from = typeof search.from === 'string' ? parseIso(search.from) : undefined;
  const call = typeof search.call === 'string' && search.call !== '' ? search.call : undefined;
  return { ...(from === undefined ? {} : { from: toIso(from) }), ...(call === undefined ? {} : { call }) };
}
