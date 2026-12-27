import { queryOptions, type QueryClient } from '@tanstack/react-query';
import { day, minute, startOfDay, toIso } from '../shared/time';
import { getBoard, getSuggestion } from './client';
import type { BoardResponse } from './schema';

export const periodLength = 2 * day;

const shared = {
  /** The board stays open all day while others plan too. */
  refetchInterval: minute,
  /** The first period and the board ask for the same data right after each other. */
  staleTime: 5_000,
  /** Without a connection a request has to fail, not to wait: the planner must see it. */
  networkMode: 'always',
} as const;

export const saveKey = ['save'];

const boardKey = ['board'];
const suggestionKey = ['suggestion'];

export function boardQuery(from: number) {
  return queryOptions({
    queryKey: [...boardKey, from],
    queryFn: ({ signal }) => getBoard(toIso(from), toIso(from + periodLength), signal),
    ...shared,
  });
}

function firstPeriodOf(board: BoardResponse, today: number): number {
  const requested = board.calls.filter((call) => call.status !== 'Planned').map((call) => Date.parse(call.requestedArrival));
  return requested.length === 0 ? today : startOfDay(Math.min(...requested));
}

/** The period to start with. Asked once, so that the board does not move by itself when calls come and go. */
export function firstPeriodQuery(client: QueryClient) {
  return queryOptions({
    queryKey: ['first-period'],
    queryFn: async () => {
      const today = startOfDay(Date.now());
      return firstPeriodOf(await client.query(boardQuery(today)), today);
    },
    ...shared,
    refetchInterval: false,
    staleTime: Infinity,
    gcTime: Infinity,
  });
}

export function suggestionQuery(callId: string) {
  return queryOptions({
    queryKey: [...suggestionKey, callId],
    queryFn: ({ signal }) => getSuggestion(callId, signal),
    ...shared,
  });
}

/** Loads the board on the screen again, and fails when that fails. */
export function reloadBoard(client: QueryClient): Promise<void> {
  return client.refetchQueries({ queryKey: boardKey, type: 'active' }, { throwOnError: true });
}

/** Loads everything again that a change to the harbour can touch. */
export async function reloadHarbour(client: QueryClient): Promise<void> {
  await Promise.all([client.invalidateQueries({ queryKey: boardKey }), client.invalidateQueries({ queryKey: suggestionKey })]);
}
