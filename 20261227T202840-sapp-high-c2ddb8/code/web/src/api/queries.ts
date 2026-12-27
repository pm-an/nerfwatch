import { queryOptions, type QueryClient } from '@tanstack/react-query';
import { DAY, startOfDay, toIso } from '../shared/time';
import { api, type Board, type Call } from './client';

export const PERIOD = 2 * DAY;

/** Every request that saves a plan has this key, so that no two of them run at once. */
export const SAVING = ['save'] as const;

export const needsPlan = (call: Call) => call.status === 'Waiting' || call.status === 'NeedsReplan';

export const boardQuery = (start: number) =>
  queryOptions({
    queryKey: ['board', start],
    queryFn: ({ signal }) => api.board(toIso(start), toIso(start + PERIOD), signal),
  });

export const suggestionQuery = (callId: string) =>
  queryOptions({
    queryKey: ['suggestion', callId],
    queryFn: ({ signal }) => api.suggestion(callId, signal),
  });

function firstDayWithWork(board: Board, today: number): number {
  const requested = board.calls.filter(needsPlan).map((call) => Date.parse(call.requestedArrival));
  return requested.length > 0 ? startOfDay(Math.min(...requested)) : today;
}

/** The first day to show. It is chosen once, when the page opens. */
export const openingQuery = queryOptions({
  queryKey: ['opening'],
  staleTime: Infinity,
  gcTime: Infinity,
  queryFn: async ({ signal }) => {
    const today = startOfDay(Date.now());
    return firstDayWithWork(await api.board(toIso(today), toIso(today + PERIOD), signal), today);
  },
});

/** Loads everything that a change to the plan can touch. It ends when the board is up to date. */
export async function reloadHarbour(client: QueryClient): Promise<void> {
  void client.invalidateQueries({ queryKey: ['suggestion'] });
  await client.invalidateQueries({ queryKey: ['board'] });
}
