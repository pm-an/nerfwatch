import { queryOptions, useIsMutating, useQueryClient } from '@tanstack/react-query';
import { DAY, midnightAtOrBefore } from '../time/time';
import { getBoard, getSuggestion } from './client';

export const VISIBLE_TIME = 2 * DAY;

const REFRESH_EVERY = 60_000;
const boardKey = ['board'];
const suggestionKey = ['suggestion'];

/** Every request that saves a plan carries this key, so that only one can run at a time. */
export const savingKey = ['saving'];

export function boardQuery(from: number) {
  return queryOptions({
    queryKey: [...boardKey, from],
    queryFn: ({ signal }) => getBoard(from, from + VISIBLE_TIME, signal),
    refetchInterval: REFRESH_EVERY,
  });
}

/** The day the board opens on. It is worked out once, so that the board does not move while the planner works. */
export const openingDayQuery = queryOptions({
  queryKey: ['openingDay'],
  queryFn: async ({ signal }) => {
    const today = midnightAtOrBefore(Date.now());
    const board = await getBoard(today, today + VISIBLE_TIME, signal);
    const open = board.calls.filter((call) => call.status === 'Waiting' || call.status === 'NeedsReplan');
    const earliest = Math.min(...open.map((call) => Date.parse(call.requestedArrival)));
    return open.length > 0 ? midnightAtOrBefore(earliest) : today;
  },
  staleTime: Infinity,
  gcTime: Infinity,
});

export function suggestionQuery(callId: string) {
  return queryOptions({ queryKey: [...suggestionKey, callId], queryFn: ({ signal }) => getSuggestion(callId, signal) });
}

/** Loads the board again, and the suggestion of the chosen call with it. */
export function useReloadHarbour() {
  const client = useQueryClient();
  return () =>
    Promise.all([client.invalidateQueries({ queryKey: boardKey }), client.invalidateQueries({ queryKey: suggestionKey })]);
}

export function useSaving() {
  const client = useQueryClient();
  return {
    isSaving: useIsMutating({ mutationKey: savingKey }) > 0,
    /** Runs a save unless one is running already; the disabled buttons only follow a moment later. */
    startSave: (save: () => void) => {
      if (client.isMutating({ mutationKey: savingKey }) === 0) {
        save();
      }
    },
  };
}
