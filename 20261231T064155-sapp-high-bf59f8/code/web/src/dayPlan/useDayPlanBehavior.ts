import { useMutation, useQueryClient } from '@tanstack/react-query';
import { useState } from 'react';
import { api, ApiError, type DayPlanStay } from '../api/client';
import { boardQuery, saveKey } from '../api/queries';
import type { ProposedStay } from '../chart/useChartBehavior';
import { useSaving } from '../shared/useSaving';

interface Proposal {
  /** What accepting sends back. */
  sent: DayPlanStay[];
  stays: ProposedStay[];
  leftOut: { id: string; vessel: string }[];
}

export function useDayPlanBehavior(from: number | null) {
  const client = useQueryClient();
  const { saving, isBusy, reload } = useSaving();
  const [proposal, setProposal] = useState<Proposal | null>(null);
  const [problem, setProblem] = useState<'changed' | 'failed' | null>(null);

  const propose = useMutation({
    mutationFn: async (start: number): Promise<Proposal> => {
      const plan = await api.dayPlan();
      // Loaded after the proposal, so that every ship in it has a name.
      const board = await client.query({ ...boardQuery(start), staleTime: 0 });
      const calls = new Map(board.calls.map((call) => [call.id, call]));
      return {
        sent: plan.stays,
        stays: plan.stays
          .map((stay) => ({
            ...stay,
            vessel: calls.get(stay.callId)?.vesselName ?? '',
            stayMinutes: calls.get(stay.callId)?.stayMinutes ?? 0,
          }))
          .sort((one, other) => Date.parse(one.arrival) - Date.parse(other.arrival)),
        leftOut: plan.leftOut.map((id) => ({ id, vessel: calls.get(id)?.vesselName ?? '' })),
      };
    },
    onSuccess: setProposal,
    onError: () => {
      setProblem('failed');
    },
  });

  const save = useMutation({
    mutationKey: saveKey,
    mutationFn: (stays: DayPlanStay[]) => api.saveDayPlan({ stays }),
    onSuccess: async () => {
      await reload();
      setProposal(null);
    },
    onError: async (error) => {
      const changed = error instanceof ApiError && (error.status === 409 || error.status === 422);
      if (changed) {
        setProposal(null);
        await reload();
      }

      setProblem(changed ? 'changed' : 'failed');
    },
  });

  return {
    proposal,
    problem,
    planning: propose.isPending,
    saving,
    plan: () => {
      if (from !== null) {
        setProblem(null);
        propose.mutate(from);
      }
    },
    accept: () => {
      if (proposal && !isBusy()) {
        setProblem(null);
        save.mutate(proposal.sent);
      }
    },
    discard: () => {
      setProblem(null);
      setProposal(null);
    },
  };
}

export type DayPlanModel = ReturnType<typeof useDayPlanBehavior>;
