import { useIsMutating, useMutation, useQueryClient } from '@tanstack/react-query';
import { useState } from 'react';
import { ApiError } from '../api/client';
import { boardQuery, proposeDayPlan, refreshHarbour, saveDayPlan, SAVE_KEY } from '../api/harbour';
import type { CallResponse, DayPlanStay } from '../api/schema';
import type { Stay } from '../chart/layout';
import { previewOf } from '../chart/stays';

type Problem = 'changed' | 'failed';

export interface Proposal {
  /** What the API proposed, to be sent back as it is. */
  request: DayPlanStay[];
  stays: Stay[];
  leftOut: { id: string; vesselName: string }[];
}

export function useDayPlanBehavior(from: Date | undefined) {
  const client = useQueryClient();
  const isSaving = useIsMutating({ mutationKey: SAVE_KEY }) > 0;
  const [proposal, setProposal] = useState<Proposal>();
  const [problem, setProblem] = useState<Problem>();

  const propose = usePropose(setProposal, setProblem);
  const accept = useAccept(setProposal, setProblem);

  return {
    proposal,
    problem,
    isPlanning: propose.isPending,
    isSaving,
    open: () => {
      if (from && !propose.isPending) {
        setProblem(undefined);
        propose.mutate(from);
      }
    },
    accept: () => {
      if (proposal && client.isMutating({ mutationKey: SAVE_KEY }) === 0) {
        setProblem(undefined);
        accept.mutate(proposal);
      }
    },
    discard: () => {
      setProblem(undefined);
      setProposal(undefined);
    },
  };
}

type Show<T> = (value: T | undefined) => void;

function usePropose(showProposal: Show<Proposal>, showProblem: Show<Problem>) {
  const client = useQueryClient();
  return useMutation({
    mutationFn: async (period: Date) => {
      const plan = await proposeDayPlan();
      const { queryKey } = boardQuery(period);
      await client.refetchQueries({ queryKey }, { throwOnError: true });
      return readProposal(plan.stays, plan.leftOut, client.getQueryData(queryKey)?.calls ?? []);
    },
    onSuccess: showProposal,
    onError: () => {
      showProblem('failed');
    },
  });
}

function useAccept(showProposal: Show<Proposal>, showProblem: Show<Problem>) {
  const client = useQueryClient();
  return useMutation({
    mutationKey: SAVE_KEY,
    mutationFn: (accepted: Proposal) => saveDayPlan({ stays: accepted.request }),
    onSuccess: async () => {
      await refreshHarbour(client);
      showProposal(undefined);
    },
    onError: async (error) => {
      if (!(error instanceof ApiError) || (error.status !== 409 && error.status !== 422)) {
        showProblem('failed');
        return;
      }
      showProposal(undefined);
      await refreshHarbour(client);
      showProblem('changed');
    },
  });
}

function readProposal(request: DayPlanStay[], leftOut: string[], calls: readonly CallResponse[]): Proposal {
  const callOf = (id: string) => {
    const call = calls.find((candidate) => candidate.id === id);
    if (!call) {
      throw new Error('The proposal has a ship that left the board in the meantime.');
    }
    return call;
  };
  return {
    request,
    stays: request
      .map((stay) => previewOf(callOf(stay.callId), stay))
      .sort((one, other) => one.arrival.getTime() - other.arrival.getTime()),
    leftOut: leftOut.map((id) => ({ id, vesselName: callOf(id).vesselName })),
  };
}
