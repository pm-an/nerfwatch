import { useIsMutating, useQueryClient } from '@tanstack/react-query';

export const savingKey = ['save'] as const;

/** Tells whether any plan is being saved, and starts a save only when none is. */
export function useSaving() {
  const client = useQueryClient();
  const isSaving = useIsMutating({ mutationKey: savingKey }) > 0;
  const startSave = (save: () => void) => {
    // Asks the client and not the last render, because a second click can come before the button is disabled.
    if (client.isMutating({ mutationKey: savingKey }) === 0) {
      save();
    }
  };
  return { isSaving, startSave };
}
