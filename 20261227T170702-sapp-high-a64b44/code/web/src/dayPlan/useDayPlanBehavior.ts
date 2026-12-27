import { useIsMutating, useMutation, useQueryClient } from '@tanstack/react-query';
import { fetchDayPlan, isRefusedWith, saveDayPlan } from '../api/client';
import { needsPlan, refreshHarbour, saveKey } from '../api/harbourQueries';
import type { BoardResponse, DayPlanResponse } from '../api/schema';
import type { Stay } from '../chart/chartModel';

export interface Proposal {
  stays: Stay[];
  leftOut: string[];
}

export function useDayPlanBehavior(board: BoardResponse | undefined) {
  const client = useQueryClient();
  const propose = useMutation({
    mutationFn: fetchDayPlan,
    // The board is read again before the proposal shows, so that every ship in it has a name.
    onSuccess: () => refreshHarbour(client),
  });
  const accept = useMutation({
    mutationKey: saveKey,
    mutationFn: (plan: DayPlanResponse) => saveDayPlan({ stays: plan.stays }),
    onSuccess: () => refreshHarbour(client),
    onError: (error) => (isOutdated(error) ? refreshHarbour(client) : undefined),
    onSettled: (_answer, error) => {
      if (!error || isOutdated(error)) {
        propose.reset();
      }
    },
  });

  return {
    canPropose: !propose.isPending && (board?.calls.some(needsPlan) ?? false),
    isPlanning: propose.isPending,
    proposal: propose.data && board ? describe(propose.data, board) : undefined,
    problem: problemOf(propose.error ?? accept.error),
    isSaving: useIsMutating({ mutationKey: saveKey }) > 0,
    propose: () => {
      accept.reset();
      propose.mutate();
    },
    accept: () => {
      if (propose.data && client.isMutating({ mutationKey: saveKey }) === 0) {
        accept.mutate(propose.data);
      }
    },
    discard: () => {
      accept.reset();
      propose.reset();
    },
  };
}

/** Whether a proposal was refused because the harbour is no longer what it was made for. */
const isOutdated = (error: unknown) => isRefusedWith(error, 409, 422);

function problemOf(error: Error | null) {
  if (!error) {
    return undefined;
  }
  return isOutdated(error) ? 'changed' : 'failed';
}

function describe(plan: DayPlanResponse, board: BoardResponse): Proposal {
  const calls = new Map(board.calls.map((call) => [call.id, call]));
  return {
    stays: plan.stays
      .flatMap(({ callId, berth, arrival }) => {
        const call = calls.get(callId);
        return call
          ? [{ callId, berth, arrival: Date.parse(arrival), vessel: call.vesselName, stayMinutes: call.stayMinutes, isProposed: true }]
          : [];
      })
      .toSorted((one, other) => one.arrival - other.arrival),
    leftOut: plan.leftOut.flatMap((id) => calls.get(id)?.vesselName ?? []),
  };
}
