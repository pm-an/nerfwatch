import { keepPreviousData, queryOptions, type QueryClient } from '@tanstack/react-query';
import { periodFrom, startOfDay } from '../shared/time';
import { fetchBoard, fetchSuggestion } from './client';
import type { BoardResponse } from './schema';

/** The board stays open all day, so it looks for the work of others by itself. */
const REFRESH_EVERY = 60_000;

const boardKey = 'board';
const suggestionKey = 'suggestion';

/** Every request that changes the plan has this key, so that only one runs at a time. */
export const saveKey = ['save'];

export const boardQuery = (start: number | undefined) =>
  queryOptions({
    queryKey: [boardKey, start],
    queryFn: ({ signal }) => loadBoard(start ?? 0, signal),
    enabled: start !== undefined,
    placeholderData: keepPreviousData,
    refetchInterval: REFRESH_EVERY,
  });

/** Where the visible period starts when nobody chose a start. It is found once and then stays. */
export const defaultStartQuery = (now: number) =>
  queryOptions({
    queryKey: ['defaultStart'],
    queryFn: async ({ signal }) => defaultStart(await loadBoard(startOfDay(now), signal), now),
    staleTime: Infinity,
    gcTime: Infinity,
  });

export const suggestionQuery = (callId: string | undefined) =>
  queryOptions({
    queryKey: [suggestionKey, callId],
    queryFn: ({ signal }) => fetchSuggestion(callId ?? '', signal),
    enabled: callId !== undefined,
    refetchInterval: REFRESH_EVERY,
  });

export async function refreshHarbour(client: QueryClient) {
  await Promise.all([
    client.invalidateQueries({ queryKey: [boardKey] }),
    client.invalidateQueries({ queryKey: [suggestionKey] }),
  ]);
}

export const needsPlan = (call: BoardResponse['calls'][number]) => call.status === 'Waiting' || call.status === 'NeedsReplan';

function loadBoard(start: number, signal: AbortSignal) {
  const { from, to } = periodFrom(start);
  return fetchBoard(new Date(from).toISOString(), new Date(to).toISOString(), signal);
}

function defaultStart(board: BoardResponse, now: number) {
  const requested = board.calls.filter(needsPlan).map((call) => Date.parse(call.requestedArrival));
  return startOfDay(requested.length > 0 ? Math.min(...requested) : now);
}

