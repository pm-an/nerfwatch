import { useIsMutating, useMutation, useQueryClient } from '@tanstack/react-query';
import { ApiError, fetchDayPlan, saveDayPlan } from '../api/client';
import { reloadBoard, reloadHarbour, savingKey } from '../api/queries';
import type { DayPlanStay } from '../api/schema';

const outdated = [409, 422];

export function useDayPlanBehavior(onClosed: () => void) {
  const client = useQueryClient();
  const isSaving = useIsMutating({ mutationKey: savingKey }) > 0;
  const propose = useProposal();
  const close = () => {
    propose.reset();
    onClosed();
  };
  const accept = useMutation({
    mutationKey: savingKey,
    mutationFn: (stays: DayPlanStay[]) => saveDayPlan({ stays }),
    onSuccess: async () => {
      await reloadHarbour(client);
      close();
    },
    onError: async (error) => {
      if (isOutdated(error)) {
        await reloadHarbour(client);
        close();
      }
    },
  });

  return {
    proposal: propose.data,
    isPlanning: propose.isPending,
    isSaving,
    problem: problemOf(propose.error ?? accept.error),
    open: () => {
      if (!propose.isPending && client.isMutating({ mutationKey: savingKey }) === 0) {
        accept.reset();
        propose.mutate();
      }
    },
    accept: () => {
      if (propose.data && client.isMutating({ mutationKey: savingKey }) === 0) {
        accept.mutate(propose.data.stays);
      }
    },
    discard: () => {
      if (!accept.isPending) {
        accept.reset();
        close();
      }
    },
  };
}

/** Asks for a plan, and loads the board with it so that every ship in the plan has a name. */
function useProposal() {
  const client = useQueryClient();
  return useMutation({
    mutationFn: async () => {
      const plan = await fetchDayPlan();
      await reloadBoard(client);
      return plan;
    },
  });
}

function isOutdated(error: Error) {
  return error instanceof ApiError && outdated.includes(error.status);
}

function problemOf(error: Error | null) {
  if (!error) {
    return null;
  }
  return isOutdated(error) ? 'changed' : 'failed';
}
