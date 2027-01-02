import { queryOptions, skipToken, useIsMutating, type QueryClient } from '@tanstack/react-query';
import { PERIOD_MS, toIso } from '../shared/time';
import { getBoard, getSuggestion } from './client';

const REFRESH_MS = 60_000;

export const queryKeys = { board: ['board'], suggestion: ['suggestion'], save: ['save'] } as const;

export const boardQuery = (from: number | undefined) =>
  queryOptions({
    queryKey: [...queryKeys.board, from ?? null],
    queryFn: from === undefined ? skipToken : ({ signal }) => getBoard(toIso(from), toIso(from + PERIOD_MS), signal),
    refetchInterval: REFRESH_MS,
  });

export const suggestionQuery = (callId: string | undefined) =>
  queryOptions({
    queryKey: [...queryKeys.suggestion, callId ?? null],
    queryFn: callId === undefined ? skipToken : ({ signal }) => getSuggestion(callId, signal),
    refetchInterval: REFRESH_MS,
  });

/** Reads the harbour again after it changed, or may have. */
export const reloadHarbour = (client: QueryClient) =>
  Promise.all([
    client.invalidateQueries({ queryKey: queryKeys.board }),
    client.invalidateQueries({ queryKey: queryKeys.suggestion }),
  ]);

/** Whether any plan is being saved; while one is, no other save may start. */
export const useSaving = () => useIsMutating({ mutationKey: queryKeys.save }) > 0;
