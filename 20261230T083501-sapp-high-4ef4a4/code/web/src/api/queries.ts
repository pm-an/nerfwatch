import { skipToken, useIsMutating, useQuery, useQueryClient } from '@tanstack/react-query';
import { api } from './client';

export const boardKey = ['board'] as const;
export const suggestionKey = ['suggestion'] as const;
export const saveKey = ['save'] as const;

/** Loads the board and the suggestions again. The board shows its own failure, unless the caller wants to know of it. */
export function useReloadHarbour() {
  const client = useQueryClient();
  return async (options?: { throwOnError: boolean }) => {
    await Promise.all([
      client.invalidateQueries({ queryKey: suggestionKey }),
      client.refetchQueries({ queryKey: boardKey, type: 'active' }, options),
    ]);
  };
}

export function useSuggestion(callId: string | undefined) {
  return useQuery({
    queryKey: [...suggestionKey, callId],
    queryFn: callId === undefined ? skipToken : () => api.suggestion(callId),
  });
}

/** Lets one save run at a time, whichever button starts it. */
export function useSingleSave() {
  const client = useQueryClient();
  const isSaving = useIsMutating({ mutationKey: saveKey }) > 0;
  const saveOnce = (save: () => void) => {
    // Asks the client itself, because a second click can come before the page shows the first.
    if (client.isMutating({ mutationKey: saveKey }) === 0) {
      save();
    }
  };
  return { isSaving, saveOnce };
}
