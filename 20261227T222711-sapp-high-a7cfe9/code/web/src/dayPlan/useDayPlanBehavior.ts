import { useMutation, useQueryClient, type QueryClient } from '@tanstack/react-query';
import { useState } from 'react';
import { ApiError, getDayPlan, saveDayPlan, type Call } from '../api/client';
import { boardQuery, refreshAfterSaving, SAVE_KEY, useSaving } from '../api/queries';
import type { ProposedStay } from '../chart/chartModel';
import { focusTop, useFocusReturn } from '../shared/focus';

export interface Proposal {
  stays: ProposedStay[];
  leftOut: Call[];
}

export type DayPlanProblem = 'changed' | 'failed';

async function loadProposal(client: QueryClient, from: number): Promise<Proposal> {
  const plan = await getDayPlan();
  // Loaded after the plan, so that every ship in it is on the board.
  const board = await client.query({ ...boardQuery(from), staleTime: 0 });
  const calls = new Map(board.calls.map((call) => [call.id, call]));
  const stays = plan.stays.flatMap((stay) => {
    const call = calls.get(stay.callId);
    return call ? [{ ...stay, call }] : [];
  });
  stays.sort((a, b) => Date.parse(a.arrival) - Date.parse(b.arrival));
  return { stays, leftOut: plan.leftOut.flatMap((id) => calls.get(id) ?? []) };
}

function save(stays: readonly ProposedStay[]) {
  return saveDayPlan(stays.map(({ callId, berth, arrival, expectedRevision }) => ({ callId, berth, arrival, expectedRevision })));
}

export function useDayPlanBehavior(from: number | undefined) {
  const client = useQueryClient();
  const saving = useSaving();
  const rememberFocus = useFocusReturn(saving);
  const [proposal, setProposal] = useState<Proposal>();
  const [problem, setProblem] = useState<DayPlanProblem>();
  const clearProblem = () => {
    setProblem(undefined);
  };
  const close = () => {
    setProposal(undefined);
    focusTop();
  };

  const propose = useMutation({
    mutationFn: (start: number) => loadProposal(client, start),
    onMutate: clearProblem,
    onSuccess: setProposal,
    onError: () => {
      setProblem('failed');
    },
  });

  const accept = useMutation({
    mutationKey: SAVE_KEY,
    mutationFn: save,
    onMutate: clearProblem,
    onSuccess: async ({ calls }) => {
      await refreshAfterSaving(client, calls);
      close();
    },
    onError: async (error) => {
      if (error instanceof ApiError && (error.status === 409 || error.status === 422)) {
        close();
        await refreshAfterSaving(client);
        setProblem('changed');
      } else {
        setProblem('failed');
      }
    },
  });

  return {
    proposal,
    problem,
    saving,
    planning: propose.isPending,
    open: () => {
      if (from !== undefined) {
        propose.mutate(from);
      }
    },
    accept: () => {
      if (proposal && client.isMutating({ mutationKey: SAVE_KEY }) === 0) {
        rememberFocus();
        accept.mutate(proposal.stays);
      }
    },
    discard: () => {
      close();
      clearProblem();
    },
  };
}

export type DayPlanBehavior = ReturnType<typeof useDayPlanBehavior>;
