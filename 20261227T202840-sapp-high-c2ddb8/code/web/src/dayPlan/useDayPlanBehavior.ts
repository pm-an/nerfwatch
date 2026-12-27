import { useIsMutating, useMutation, useQueryClient } from '@tanstack/react-query';
import { useState } from 'react';
import { ApiError, api, type Board, type Call, type DayPlan, type DayPlanStay } from '../api/client';
import { boardQuery, reloadHarbour, SAVING } from '../api/queries';

interface NamedDayPlan {
  stays: { call: Call; stay: DayPlanStay }[];
  leftOut: Call[];
}

type DayPlanProblem = 'changed' | 'failed';

class HarbourChanged extends Error {}

const isOutdated = (error: Error) =>
  error instanceof HarbourChanged || (error instanceof ApiError && (error.status === 409 || error.status === 422));

const problemOf = (error: Error): DayPlanProblem => (isOutdated(error) ? 'changed' : 'failed');

/** Gives every ship in a plan its name, from a board that is at least as new as the plan. */
function withNames(plan: DayPlan, board: Board): NamedDayPlan {
  const calls = new Map(board.calls.map((call) => [call.id, call]));
  const callOf = (id: string) => {
    const call = calls.get(id);
    if (!call) {
      throw new HarbourChanged(`Call ${id} left the lists while the day was planned.`);
    }
    return call;
  };
  return { stays: plan.stays.map((stay) => ({ call: callOf(stay.callId), stay })), leftOut: plan.leftOut.map(callOf) };
}

function useProposing(onSuccess: (proposal: NamedDayPlan) => void, onError: (error: Error) => void) {
  const client = useQueryClient();
  return useMutation({
    mutationFn: async (from: number) => {
      const plan = await api.proposeDayPlan();
      return withNames(plan, await client.query({ ...boardQuery(from), staleTime: 0 }));
    },
    onSuccess,
    onError,
  });
}

export function useDayPlanBehavior(start: number | null, onSaved: (calls: readonly Call[]) => void) {
  const client = useQueryClient();
  const [proposal, setProposal] = useState<NamedDayPlan | null>(null);
  const [problem, setProblem] = useState<DayPlanProblem | null>(null);
  const isSaving = useIsMutating({ mutationKey: SAVING }) > 0;

  const propose = useProposing(setProposal, (error) => { setProblem(problemOf(error)); });
  const accept = useMutation({
    mutationKey: SAVING,
    mutationFn: ({ stays }: NamedDayPlan) => api.saveDayPlan({ stays: stays.map(({ stay }) => stay) }),
    onSuccess: async ({ calls }) => {
      onSaved(calls);
      await reloadHarbour(client);
      setProposal(null);
    },
    onError: async (error) => {
      if (isOutdated(error)) {
        setProposal(null);
        await reloadHarbour(client);
      }
      setProblem(problemOf(error));
    },
  });

  const planDay = () => {
    if (start !== null && !propose.isPending) {
      setProblem(null);
      propose.mutate(start);
    }
  };
  const acceptProposal = () => {
    if (proposal && client.isMutating({ mutationKey: SAVING }) === 0) {
      setProblem(null);
      accept.mutate(proposal);
    }
  };
  const discard = () => {
    setProblem(null);
    setProposal(null);
  };
  return { proposal, problem, isPlanning: propose.isPending, isSaving, planDay, accept: acceptProposal, discard };
}

export type DayPlanBehavior = ReturnType<typeof useDayPlanBehavior>;
