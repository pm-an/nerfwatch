import { useIsMutating, useQueryClient } from '@tanstack/react-query';
import { boardKey, saveKey, suggestionKey } from '../api/queries';

export function useSaving() {
  const client = useQueryClient();
  const saving = useIsMutating({ mutationKey: saveKey }) > 0;
  return {
    saving,
    /** Asks the cache, which knows of a save before the next render does. */
    isBusy: () => client.isMutating({ mutationKey: saveKey }) > 0,
    /** Loads what a save, or someone else's change, may have altered. */
    reload: () =>
      Promise.all([
        client.invalidateQueries({ queryKey: boardKey }),
        client.invalidateQueries({ queryKey: suggestionKey }),
      ]),
  };
}
