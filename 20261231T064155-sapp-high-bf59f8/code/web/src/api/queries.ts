import { queryOptions } from '@tanstack/react-query';
import { DAY, PERIOD, toIso } from '../shared/time';
import { api } from './client';

export const boardKey = ['board'] as const;
export const suggestionKey = ['suggestion'] as const;

/** Every mutation that saves a plan carries this key, so that only one runs at a time. */
export const saveKey = ['save'] as const;

/** The board of the 48 hours that start at a moment. */
export const boardQuery = (from: number) =>
  queryOptions({
    queryKey: [...boardKey, from, PERIOD],
    queryFn: ({ signal }) => api.board(toIso(from), toIso(from + PERIOD), signal),
  });

/** A wider board, to find a call that was planned outside the visible period. */
export const surroundingsQuery = (from: number) =>
  queryOptions({
    queryKey: [...boardKey, from, 'surroundings'],
    queryFn: ({ signal }) => api.board(toIso(from - 7 * DAY), toIso(from + 24 * DAY), signal),
  });

export const suggestionQuery = (callId: string) =>
  queryOptions({
    queryKey: [...suggestionKey, callId],
    queryFn: ({ signal }) => api.suggestion(callId, signal),
  });
