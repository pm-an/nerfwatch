import { queryOptions, type QueryClient } from '@tanstack/react-query';
import { addHours, defaultStart, periodHours } from '../shared/time';
import { fetchBoard, fetchSuggestion } from './client';
import type { CallResponse } from './schema';

const boardKey = ['board'];
const suggestionKey = ['suggestion'];
const refreshEvery = 60_000;

/** Marks every request that saves a plan, so that only one runs at a time. */
export const savingKey = ['save'];

/** A call that waits for a place, for the first time or again. */
export function needsPlan(call: CallResponse) {
  return call.status === 'Waiting' || call.status === 'NeedsReplan';
}

export function boardQuery(start: string) {
  return queryOptions({
    queryKey: [...boardKey, start],
    queryFn: () => fetchBoard(start, addHours(start, periodHours)),
    refetchInterval: refreshEvery,
  });
}

/** The start of the period for a page that opens without one. It is chosen once and then stays. */
export const defaultStartQuery = queryOptions({
  queryKey: ['default-start'],
  queryFn: async () => {
    const today = defaultStart([]);
    const board = await fetchBoard(today, addHours(today, periodHours));
    return defaultStart(board.calls.filter(needsPlan).map((call) => call.requestedArrival));
  },
  staleTime: Infinity,
  gcTime: Infinity,
});

export function suggestionQuery(callId: string) {
  return queryOptions({ queryKey: [...suggestionKey, callId], queryFn: () => fetchSuggestion(callId) });
}

/** Loads the state of the harbour again wherever it is on the screen. */
export async function reloadHarbour(client: QueryClient) {
  await Promise.all([
    client.invalidateQueries({ queryKey: boardKey }),
    client.invalidateQueries({ queryKey: suggestionKey }),
  ]);
}

/** Loads the board again and fails when that is not possible. */
export async function reloadBoard(client: QueryClient) {
  await client.refetchQueries({ queryKey: boardKey, type: 'active' }, { throwOnError: true });
}
