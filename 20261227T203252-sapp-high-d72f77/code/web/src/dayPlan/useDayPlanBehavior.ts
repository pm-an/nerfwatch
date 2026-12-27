import { useMutation, useMutationState, useQueryClient } from '@tanstack/react-query';
import { useState } from 'react';
import { ApiError, proposeDayPlan, saveDayPlan, type Call, type DayPlanStay } from '../api/client';
import { boardQuery, isSaving, queryKeys, refreshHarbour } from '../api/queries';

export interface ProposedStay extends DayPlanStay {
  vessel: string;
  stayMinutes: number;
}

export interface Proposal {
  stays: ProposedStay[];
  leftOut: { id: string; vessel: string }[];
}

type Problem = 'changed' | 'failed' | undefined;

/** Gives every ship of a plan its name, and lists the stays in order of arrival. */
const useAsk = (start: number) => {
  const client = useQueryClient();
  return async (): Promise<Proposal> => {
    const plan = await proposeDayPlan();
    const board = await client.query({ ...boardQuery(start), staleTime: 0 });
    const calls = new Map<string, Call>(board.calls.map((call) => [call.id, call]));
    const vessel = (id: string) => calls.get(id)?.vesselName ?? id;
    return {
      stays: plan.stays
        .map((stay) => ({ ...stay, vessel: vessel(stay.callId), stayMinutes: calls.get(stay.callId)?.stayMinutes ?? 0 }))
        .sort((a, b) => Date.parse(a.arrival) - Date.parse(b.arrival)),
      leftOut: plan.leftOut.map((id) => ({ id, vessel: vessel(id) })),
    };
  };
};

/** Saves a whole proposal. It goes away once saved, or when the harbour no longer allows it. */
const useAccept = (close: () => void, report: (problem: Problem) => void) => {
  const client = useQueryClient();
  return useMutation({
    mutationKey: [...queryKeys.save, 'dayPlan'],
    mutationFn: (stays: readonly ProposedStay[]) =>
      saveDayPlan(stays.map(({ callId, berth, arrival, expectedRevision }) => ({ callId, berth, arrival, expectedRevision }))),
    onMutate: () => {
      report(undefined);
    },
    onSuccess: async () => {
      await refreshHarbour(client);
      close();
    },
    onError: async (error) => {
      const changed = error instanceof ApiError && (error.status === 409 || error.status === 422);
      report(changed ? 'changed' : 'failed');
      if (changed) {
        close();
        await refreshHarbour(client);
      }
    },
  });
};

export const useDayPlanBehavior = (start: number) => {
  const client = useQueryClient();
  const [proposal, setProposal] = useState<Proposal>();
  const [problem, setProblem] = useState<Problem>();
  const close = () => {
    setProposal(undefined);
  };
  const ask = useMutation({
    mutationFn: useAsk(start),
    onMutate: () => {
      setProblem(undefined);
    },
    onSuccess: setProposal,
    onError: () => {
      setProblem('failed');
    },
  });
  const accept = useAccept(close, setProblem);
  const saving = useMutationState({ filters: { mutationKey: queryKeys.save, status: 'pending' } }).length > 0;

  return {
    proposal,
    problem,
    planning: ask.isPending,
    saving,
    plan: () => {
      ask.mutate();
    },
    accept: () => {
      if (proposal && !isSaving(client)) {
        accept.mutate(proposal.stays);
      }
    },
    discard: () => {
      close();
      setProblem(undefined);
    },
  };
};

export type DayPlanBehavior = ReturnType<typeof useDayPlanBehavior>;
