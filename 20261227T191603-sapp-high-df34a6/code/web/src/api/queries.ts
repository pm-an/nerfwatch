import { queryOptions, useIsMutating, useQueryClient } from '@tanstack/react-query';
import { DAY, HOUR, midnightBefore, toIso, type Period } from '../shared/time';
import { api } from './client';
import type { CallResponse } from './schema';

export const VISIBLE = 48 * HOUR;

/** How long another planner's change may stay unseen on a board that is open all day. */
const REFRESH_EVERY = HOUR / 60;

const LOOK_BACK = 14 * DAY;
const LONGEST_PERIOD = 31 * DAY;

/** Every change that is saved has this key, so that only one runs at a time. */
export const SAVING = ['saving'];

export function isOpen(call: CallResponse): boolean {
  return call.status === 'Waiting' || call.status === 'NeedsReplan';
}

export function visiblePeriod(start: number): Period {
  return { from: start, to: start + VISIBLE };
}

export function boardQuery(start: number) {
  const { from, to } = visiblePeriod(start);
  return queryOptions({
    queryKey: ['board', start],
    queryFn: ({ signal }) => api.board(toIso(from), toIso(to), signal),
    refetchInterval: REFRESH_EVERY,
  });
}

/** Where the board opens. It is asked once and stays the same until the page is opened again. */
export function openingStartQuery() {
  return queryOptions({
    queryKey: ['opening-start'],
    queryFn: async ({ signal }) => {
      const today = midnightBefore(Date.now());
      const board = await api.board(toIso(today), toIso(today + VISIBLE), signal);
      const requested = board.calls.filter(isOpen).map((call) => Date.parse(call.requestedArrival));
      return requested.length === 0 ? today : midnightBefore(Math.min(...requested));
    },
    staleTime: Infinity,
    gcTime: Infinity,
  });
}

/** Finds a planned call outside the visible period, in the widest period that the API gives. */
export function distantCallQuery(callId: string, start: number) {
  const from = start - LOOK_BACK;
  return queryOptions({
    queryKey: ['board', start, callId],
    queryFn: async ({ signal }) => {
      const board = await api.board(toIso(from), toIso(from + LONGEST_PERIOD), signal);
      return board.calls.find((call) => call.id === callId) ?? null;
    },
  });
}

export function suggestionQuery(callId: string) {
  return queryOptions({
    queryKey: ['suggestion', callId],
    queryFn: async ({ signal }) => (await api.suggestion(callId, signal)).slot,
    refetchInterval: REFRESH_EVERY,
  });
}

/** Loads the board and the suggestions again. */
export function useRefresh(): () => Promise<void> {
  const client = useQueryClient();
  return async () => {
    await Promise.all([
      client.invalidateQueries({ queryKey: ['board'] }),
      client.invalidateQueries({ queryKey: ['suggestion'] }),
    ]);
  };
}

export function useSaving() {
  const client = useQueryClient();
  return {
    isSaving: useIsMutating({ mutationKey: SAVING }) > 0,
    /** Also true between a click and the next drawing, when buttons still look free. */
    isBusy: () => client.isMutating({ mutationKey: SAVING }) > 0,
  };
}
