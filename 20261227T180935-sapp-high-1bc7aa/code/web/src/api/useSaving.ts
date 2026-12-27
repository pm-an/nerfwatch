import { useIsMutating, useQueryClient } from '@tanstack/react-query';
import { saveKey } from './queries';

/** Lets only one save run at a time, also when two clicks come before the buttons are disabled. */
export function useSaving() {
  const client = useQueryClient();
  const isSaving = useIsMutating({ mutationKey: saveKey }) > 0;
  const startSave = (save: () => void) => {
    if (client.isMutating({ mutationKey: saveKey }) === 0) {
      save();
    }
  };
  return { isSaving, startSave };
}
