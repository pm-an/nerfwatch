import { useIsMutating, useMutation, useQuery, useQueryClient } from '@tanstack/react-query';
import { api, ApiError, type Board } from '../api/client';
import { reloadHarbour, saveKey, suggestionQuery } from '../api/queries';
import { passableWindows } from '../chart/water';
import { PERIOD } from '../time';
import { usePlanForm, type Plan } from './usePlanForm';

export interface PlanPanelProps {
  board: Board;
  from: number;
  callId: string;
  onClose: () => void;
}

function problemOf(error: Error | null) {
  if (!error) {
    return null;
  }

  if (error instanceof ApiError && error.status === 422) {
    return { kind: 'rejected' as const, violations: error.violations };
  }

  return { kind: error instanceof ApiError && error.status === 409 ? ('conflict' as const) : ('failed' as const), violations: [] };
}

function useSavePlan(callId: string) {
  const client = useQueryClient();
  return useMutation({
    mutationKey: saveKey,
    mutationFn: (plan: Plan & { expectedRevision: number }) => api.plan(callId, plan),
    onSuccess: () => reloadHarbour(client),
    onError: async (error) => {
      if (error instanceof ApiError && error.status === 409) {
        await reloadHarbour(client);
      }
    },
  });
}

export function usePlanPanelBehavior({ board, from, callId, onClose }: PlanPanelProps) {
  const saving = useIsMutating({ mutationKey: saveKey }) > 0;
  const suggestion = useQuery(suggestionQuery(callId));
  const save = useSavePlan(callId);
  // A saved call may move out of the period, and then only the answer to the save still knows it.
  const call = board.calls.find((found) => found.id === callId) ?? save.data;
  const slot = suggestion.data?.slot ?? null;

  const send = (plan: Plan) => {
    if (call && !saving) {
      save.mutate({ ...plan, expectedRevision: call.revision }, { onSuccess: () => { form.clear(); } });
    }
  };
  const form = usePlanForm({
    initialBerth: call?.plannedBerth ?? board.berths[0]?.code ?? '',
    onPlan: send,
    onWrongFormat: () => { save.reset(); },
  });

  return {
    call,
    windows: call ? passableWindows(board, call.draught, { from, to: from + PERIOD }) : [],
    berths: board.berths.map((found) => found.code),
    suggestion: {
      slot,
      loading: suggestion.isPending,
      failed: suggestion.isError,
      stale: suggestion.isFetching,
      retry: () => { void suggestion.refetch(); },
    },
    form,
    accept: () => {
      if (slot) {
        form.dismissError();
        send({ berth: slot.berth, arrival: slot.arrival });
      }
    },
    saving,
    problem: problemOf(save.error),
    onClose,
  };
}

export type PlanPanelModel = ReturnType<typeof usePlanPanelBehavior>;
