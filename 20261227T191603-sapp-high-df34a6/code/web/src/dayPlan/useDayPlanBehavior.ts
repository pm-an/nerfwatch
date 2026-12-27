import { useMutation, useQueryClient } from '@tanstack/react-query';
import { useState } from 'react';
import { ApiError, api } from '../api/client';
import { SAVING, boardQuery, useRefresh, useSaving } from '../api/queries';
import type { CallResponse, DayPlanResponse } from '../api/schema';
import type { Ship } from '../chart/layout';

export interface Proposal {
  plan: DayPlanResponse;
  ships: Ship[];
  leftOut: { callId: string; vessel: string }[];
}

function toProposal(plan: DayPlanResponse, calls: readonly CallResponse[]): Proposal {
  const known = new Map(calls.map((call) => [call.id, call]));
  const ships = plan.stays.flatMap((stay): Ship[] => {
    const call = known.get(stay.callId);
    return call
      ? [
          {
            callId: call.id,
            vessel: call.vesselName,
            berth: stay.berth,
            arrival: Date.parse(stay.arrival),
            stayMinutes: call.stayMinutes,
            kind: 'proposed',
          },
        ]
      : [];
  });
  return {
    plan,
    ships: ships.toSorted((one, other) => one.arrival - other.arrival),
    leftOut: plan.leftOut.flatMap((callId) => {
      const call = known.get(callId);
      return call ? [{ callId, vessel: call.vesselName }] : [];
    }),
  };
}

function hasHarbourChanged(error: Error | null): boolean {
  return error instanceof ApiError && (error.status === 409 || error.status === 422);
}

export function useDayPlanBehavior(start: number, openCalls: readonly CallResponse[]) {
  const client = useQueryClient();
  const refresh = useRefresh();
  const saving = useSaving();
  const [proposal, setProposal] = useState<Proposal | null>(null);

  const propose = useMutation({
    mutationFn: async () => {
      const plan = await api.proposeDayPlan();
      const board = await client.query(boardQuery(start));
      return toProposal(plan, board.calls);
    },
    onSuccess: setProposal,
  });
  const close = () => {
    setProposal(null);
  };
  const accept = useMutation({
    mutationKey: SAVING,
    mutationFn: ({ plan }: Proposal) => api.saveDayPlan({ stays: plan.stays }),
    onSuccess: async () => {
      close();
      await refresh();
    },
    onError: async (error) => {
      if (hasHarbourChanged(error)) {
        close();
        await refresh();
      }
    },
  });

  const error = accept.error ?? propose.error;
  return {
    proposal,
    canPropose: openCalls.length > 0,
    isPlanning: propose.isPending,
    isSaving: saving.isSaving,
    alert: error ? (hasHarbourChanged(accept.error) ? ('changed' as const) : ('failed' as const)) : null,
    propose: () => {
      if (!propose.isPending) {
        accept.reset();
        propose.mutate();
      }
    },
    accept: () => {
      if (proposal && !saving.isBusy()) {
        propose.reset();
        accept.mutate(proposal);
      }
    },
    discard: () => {
      accept.reset();
      propose.reset();
      close();
    },
  };
}

export type DayPlanBehavior = ReturnType<typeof useDayPlanBehavior>;
