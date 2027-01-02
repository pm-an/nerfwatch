import { keepPreviousData, queryOptions, useIsMutating, useQuery, useQueryClient } from '@tanstack/react-query';
import { getBoard, getSuggestion } from './client';
import { periodEnd, toIso } from '../shared/time';

// The board stays open all day while other planners work too.
const refreshEvery = 60_000;
const boardKey = 'board';
const suggestionKey = 'suggestion';

/** Marks every request that saves a plan, so that only one runs at a time. */
export const savingKey = ['saving'];

export const boardQuery = (start: number) =>
  queryOptions({
    queryKey: [boardKey, start],
    queryFn: ({ signal }) => getBoard(toIso(start), toIso(periodEnd(start)), signal),
    placeholderData: keepPreviousData,
    refetchInterval: refreshEvery,
  });

export function useSuggestion(callId: string | undefined) {
  return useQuery({
    queryKey: [suggestionKey, callId],
    queryFn: ({ signal }) => getSuggestion(callId ?? '', signal),
    enabled: callId !== undefined,
    refetchInterval: refreshEvery,
  });
}

/** Loads the board and the suggestions on the screen again, and resolves when they are there. */
export function useReloadHarbour() {
  const client = useQueryClient();
  return () =>
    Promise.all([client.invalidateQueries({ queryKey: [boardKey] }), client.invalidateQueries({ queryKey: [suggestionKey] })]);
}

/** Whether a plan is being saved now, and a check for handlers that run before the next render. */
export function useSaving() {
  const client = useQueryClient();
  return {
    isSaving: useIsMutating({ mutationKey: savingKey }) > 0,
    whenIdle: (save: () => void) => {
      if (client.isMutating({ mutationKey: savingKey }) === 0) {
        save();
      }
    },
  };
}
