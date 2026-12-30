import { useIsMutating, useMutation, useQueryClient, type QueryClient } from '@tanstack/react-query';
import { useState } from 'react';
import { ApiError, getDayPlan, putDayPlan, type Call, type Stay } from '../api/client';
import { boardQuery, loadBoard, refreshHarbour, SAVE_KEY } from '../api/queries';

export interface Proposal {
  stays: Stay[];
  leftOut: string[];
  calls: Call[];
}

type Problem = 'changed' | 'failed' | null;

/** A proposal together with the board loaded after it, so that every ship in it has a name. */
async function proposalFor(client: QueryClient, from: number): Promise<Proposal> {
  const plan = await getDayPlan();
  const board = await loadBoard(from);
  client.setQueryData(boardQuery(from).queryKey, board);
  const stays = [...plan.stays].sort((a, b) => Date.parse(a.arrival) - Date.parse(b.arrival));
  return { stays, leftOut: plan.leftOut, calls: board.calls };
}

function useAccept(setProposal: (proposal: null) => void, setProblem: (problem: Problem) => void) {
  const client = useQueryClient();
  return useMutation({
    mutationKey: SAVE_KEY,
    mutationFn: putDayPlan,
    onMutate: () => {
      setProblem(null);
    },
    onSuccess: async () => {
      await refreshHarbour(client);
      setProposal(null);
    },
    onError: async (error) => {
      if (error instanceof ApiError && (error.status === 409 || error.status === 422)) {
        setProposal(null);
        setProblem('changed');
        await refreshHarbour(client);
      } else {
        setProblem('failed');
      }
    },
  });
}

export function useDayPlanBehavior(from: number | null) {
  const client = useQueryClient();
  const [proposal, setProposal] = useState<Proposal | null>(null);
  const [problem, setProblem] = useState<Problem>(null);
  const busy = useIsMutating({ mutationKey: SAVE_KEY }) > 0;
  const propose = useMutation({
    mutationFn: (start: number) => proposalFor(client, start),
    onMutate: () => {
      setProblem(null);
    },
    onSuccess: setProposal,
    onError: () => {
      setProblem('failed');
    },
  });
  const accept = useAccept(setProposal, setProblem);

  return {
    proposal,
    problem,
    planning: propose.isPending,
    busy,
    open: () => {
      if (from !== null) {
        propose.mutate(from);
      }
    },
    accept: () => {
      if (proposal && client.isMutating({ mutationKey: SAVE_KEY }) === 0) {
        accept.mutate(proposal.stays);
      }
    },
    discard: () => {
      setProposal(null);
      setProblem(null);
    },
  };
}

export type DayPlanBehavior = ReturnType<typeof useDayPlanBehavior>;
