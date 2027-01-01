import { DAY } from '../shared/time';

export interface BoardSearch {
  /** Start of the visible period as an ISO time. */
  from?: string;
  /** Id of the chosen call. */
  call?: string;
}

const EARLIEST = Date.parse('0001-01-01T00:00:00Z');
const LATEST = Date.parse('9999-12-31T00:00:00Z') - 3 * DAY;

/** Leaves out what the board cannot use, so that a damaged link still opens it. */
export function readSearch(search: Record<string, unknown>): BoardSearch {
  const from = typeof search.from === 'string' ? Date.parse(search.from) : Number.NaN;
  return {
    ...(from >= EARLIEST && from <= LATEST ? { from: new Date(from).toISOString() } : {}),
    ...(typeof search.call === 'string' ? { call: search.call } : {}),
  };
}
