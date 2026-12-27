import { keepPreviousData, queryOptions } from '@tanstack/react-query';
import { periodEnd, toIso } from '../shared/time';
import { api } from './client';

const refreshEvery = 60_000;

export const boardKey = ['board'] as const;
export const suggestionKey = ['suggestion'] as const;

export const boardQuery = (from: number) =>
  queryOptions({
    queryKey: [...boardKey, from],
    queryFn: ({ signal }) => api.board(toIso(from), toIso(periodEnd(from)), signal),
    placeholderData: keepPreviousData,
    refetchInterval: refreshEvery,
  });

export const suggestionQuery = (callId: string) =>
  queryOptions({ queryKey: [...suggestionKey, callId], queryFn: ({ signal }) => api.suggestion(callId, signal) });
