import { useIsMutating, useMutation, useQueryClient, type UseMutationResult } from '@tanstack/react-query';
import { ApiError } from './client';
import { reloadHarbour, saveKey } from './queries';

interface SaveOptions<TInput> {
  save: (input: TInput) => Promise<unknown>;
  onSaved: () => void;
  onRefused?: (error: Error) => void;
}

/** Whether the API refused because the harbour is not what the planner saw. */
export function isOutdated(error: Error): boolean {
  return error instanceof ApiError && (error.status === 409 || error.status === 422);
}

/** Saves one plan at a time in the whole app, and shows the new harbour before the save counts as done. */
export function useSave<TInput>({ save, onSaved, onRefused }: SaveOptions<TInput>): UseMutationResult<unknown, Error, TInput> & { start: (input: TInput) => void } {
  const client = useQueryClient();
  const mutation = useMutation({
    mutationKey: saveKey,
    networkMode: 'always',
    mutationFn: save,
    onSuccess: async () => {
      await reloadHarbour(client);
      onSaved();
    },
    onError: async (error) => {
      if (isOutdated(error)) {
        await reloadHarbour(client);
      }

      onRefused?.(error);
    },
  });
  const start = (input: TInput) => {
    if (client.isMutating({ mutationKey: saveKey }) === 0) {
      mutation.mutate(input);
    }
  };
  return { ...mutation, start };
}

export function useIsSaving(): boolean {
  return useIsMutating({ mutationKey: saveKey }) > 0;
}
