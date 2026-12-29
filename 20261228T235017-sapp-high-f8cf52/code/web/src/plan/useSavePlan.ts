import { useMutation, useQueryClient } from '@tanstack/react-query';
import { ApiError, putPlan, type Call, type Slot } from '../api/client';
import { reloadHarbour, saveKey, useSaving } from '../api/queries';

function problemOf(error: Error | null) {
  if (!error) {
    return undefined;
  }
  if (error instanceof ApiError && error.status === 422) {
    return { kind: 'violations' as const, codes: error.violations };
  }
  return { kind: error instanceof ApiError && error.status === 409 ? ('conflict' as const) : ('failed' as const) };
}

/** Saves a berth and time for the listed call, one save at a time. */
export function useSavePlan(listed: Call, onSettled: () => void) {
  const client = useQueryClient();
  const saving = useSaving();
  const save = useMutation({
    mutationKey: saveKey,
    mutationFn: (plan: Slot & { revision: number }) =>
      putPlan(listed.id, { berth: plan.berth, arrival: plan.arrival, expectedRevision: plan.revision }),
    onSuccess: () => reloadHarbour(client),
    onError: async (error) => {
      if (error instanceof ApiError && error.status === 409) {
        await reloadHarbour(client);
      }
    },
    onSettled,
  });
  // Until the board has loaded again, the answer of the save is newer than what it lists.
  const call = save.data && save.data.revision > listed.revision ? save.data : listed;

  return {
    call,
    saving,
    problem: problemOf(save.error),
    send: (slot: Slot) => {
      if (!saving) {
        save.mutate({ ...slot, revision: call.revision });
      }
    },
  };
}
