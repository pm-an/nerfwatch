import { queryOptions, useIsMutating, type QueryClient } from '@tanstack/react-query';
import { periodEnd } from '../time/period';
import { toIso } from '../time/time';
import { getBoard, getSuggestion } from './client';

const HARBOUR = 'harbour';
const REFRESH_MS = 60_000;

/** Every request that saves a plan carries this key, so that no button starts a second one. */
export const SAVE_KEY = ['save'];

export function boardQuery(start: number) {
  return queryOptions({
    queryKey: [HARBOUR, 'board', start],
    queryFn: ({ signal }) => getBoard(toIso(start), toIso(periodEnd(start)), signal),
    refetchInterval: REFRESH_MS,
  });
}

export function suggestionQuery(callId: string) {
  return queryOptions({
    queryKey: [HARBOUR, 'suggestion', callId],
    queryFn: ({ signal }) => getSuggestion(callId, signal),
    refetchInterval: REFRESH_MS,
  });
}

/** Loads everything on the screen again after the harbour changed. */
export function reloadHarbour(client: QueryClient): Promise<void> {
  return client.invalidateQueries({ queryKey: [HARBOUR] });
}

export function useIsSaving(): boolean {
  return useIsMutating({ mutationKey: SAVE_KEY }) > 0;
}
