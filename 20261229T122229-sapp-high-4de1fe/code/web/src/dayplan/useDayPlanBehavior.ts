import { useMutation, useQueryClient } from '@tanstack/react-query';
import { useMemo, useState } from 'react';
import { api, ApiError, type DayPlan, type DayPlanStay } from '../api/client';
import { boardQuery, reloadHarbour, saveKey, useIsSaving } from '../api/queries';
import type { Stay } from '../chart/layout';
import { parseTime } from '../shared/time';

const hasHarbourChanged = (error: Error) => error instanceof ApiError && (error.status === 409 || error.status === 422);

/** A proposal with the calls it speaks of, taken from a board loaded after it. */
function usePropose(from: number) {
  const client = useQueryClient();
  return useMutation({
    mutationFn: async () => {
      const plan: DayPlan = await api.proposeDayPlan();
      const board = await client.query({ ...boardQuery(from), staleTime: 0 });
      const calls = new Map(board.calls.map((call) => [call.id, call]));
      const stays: Stay[] = plan.stays
        .flatMap((stay) => {
          const call = calls.get(stay.callId);
          const arrival = parseTime(stay.arrival) ?? 0;
          return call ? [{ call, kind: 'proposed' as const, berth: stay.berth, arrival }] : [];
        })
        .sort((a, b) => a.arrival - b.arrival);
      const leftOut = plan.leftOut.map((id) => ({ id, name: calls.get(id)?.vesselName ?? id }));
      return { plan, stays, leftOut };
    },
  });
}

export function useDayPlanBehavior(from: number) {
  const client = useQueryClient();
  const saving = useIsSaving();
  const [changed, setChanged] = useState(false);
  const propose = usePropose(from);
  const accept = useMutation({
    mutationKey: saveKey,
    mutationFn: (stays: DayPlanStay[]) => api.saveDayPlan(stays),
    onSuccess: async () => {
      await reloadHarbour(client);
      propose.reset();
    },
    onError: async (error) => {
      if (hasHarbourChanged(error)) {
        propose.reset();
        await reloadHarbour(client);
        setChanged(true);
      }
    },
  });
  const proposal = propose.data;
  const offered = useMemo(() => proposal?.stays ?? [], [proposal]);

  return {
    proposal,
    offered,
    planning: propose.isPending,
    saving,
    changed,
    failed: propose.isError || (accept.isError && !hasHarbourChanged(accept.error)),
    ask: () => {
      setChanged(false);
      accept.reset();
      propose.mutate();
    },
    accept: () => {
      if (proposal && !saving) {
        accept.mutate(proposal.plan.stays);
      }
    },
    discard: () => {
      accept.reset();
      propose.reset();
    },
  };
}

export type DayPlanModel = ReturnType<typeof useDayPlanBehavior>;
