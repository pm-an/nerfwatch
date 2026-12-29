import { skipToken, useIsMutating, useQuery, type QueryClient } from '@tanstack/react-query';
import { getSuggestion, type Call } from './client';

export const boardKey = ['board'] as const;
const suggestionKey = ['suggestion'] as const;
export const saveKey = ['save'] as const;

export function useSuggestion(call: Call | undefined) {
  return useQuery({
    queryKey: [...suggestionKey, call?.id, call?.revision],
    queryFn: call ? ({ signal }) => getSuggestion(call.id, signal) : skipToken,
  });
}

/** True while any plan is being saved, so that no button starts a second save. */
export function useSaving() {
  return useIsMutating({ mutationKey: saveKey }) > 0;
}

export async function reloadHarbour(client: QueryClient) {
  await Promise.all([
    client.invalidateQueries({ queryKey: boardKey }),
    client.invalidateQueries({ queryKey: suggestionKey }),
  ]);
}
