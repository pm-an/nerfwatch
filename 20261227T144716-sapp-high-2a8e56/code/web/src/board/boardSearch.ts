export interface BoardSearch {
  /** Start of the visible period, as an ISO time. */
  from?: string;
  /** Id of the chosen call. */
  call?: string;
}

/** Keeps what the board understands of an address that anyone may have typed. */
export function readBoardSearch(search: Record<string, unknown>): BoardSearch {
  const from = typeof search.from === 'string' && !Number.isNaN(Date.parse(search.from)) ? search.from : undefined;
  const call = typeof search.call === 'string' || typeof search.call === 'number' ? String(search.call) : undefined;
  return { ...(from === undefined ? {} : { from }), ...(call ? { call } : {}) };
}
