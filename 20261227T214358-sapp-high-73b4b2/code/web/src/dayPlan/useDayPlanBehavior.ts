import { useIsMutating, useMutation, useQueryClient } from '@tanstack/react-query';
import { useState } from 'react';
import { ApiError } from '../api/client';
import { boardQuery, getDayPlan, refreshHarbour, SAVE, saveDayPlan, type DayPlanStay } from '../api/harbour';
import { toProposal, type Proposal } from './proposal';

export type DayPlanProblem = 'changed' | 'failed';

const harbourChanged = (error: Error) => error instanceof ApiError && (error.status === 409 || error.status === 422);

export function useDayPlanBehavior(from: number) {
  const client = useQueryClient();
  const [proposal, setProposal] = useState<Proposal>();
  const [problem, setProblem] = useState<DayPlanProblem>();
  const saving = useIsMutating({ mutationKey: SAVE }) > 0;

  const propose = useMutation({
    mutationFn: async () => {
      const plan = await getDayPlan();
      // A board request already under way may be older than the plan.
      await client.cancelQueries({ queryKey: boardQuery(from).queryKey });
      const { board } = await client.query({ ...boardQuery(from), staleTime: 0 });
      return toProposal(plan, board.calls);
    },
    onMutate: () => {
      setProblem(undefined);
    },
    onSuccess: setProposal,
    onError: () => {
      setProblem('failed');
    },
  });

  const save = useMutation({
    mutationKey: SAVE,
    mutationFn: (stays: DayPlanStay[]) => saveDayPlan(stays),
    onMutate: () => {
      setProblem(undefined);
    },
    onSuccess: async () => {
      await refreshHarbour(client);
      setProposal(undefined);
    },
    onError: async (error) => {
      if (harbourChanged(error)) {
        setProposal(undefined);
        setProblem('changed');
        await refreshHarbour(client);
      } else {
        setProblem('failed');
      }
    },
  });

  const accept = () => {
    if (proposal && client.isMutating({ mutationKey: SAVE }) === 0) {
      save.mutate(proposal.stays.map(({ stay }) => stay));
    }
  };

  const discard = () => {
    setProposal(undefined);
    setProblem(undefined);
  };

  const open = () => {
    propose.mutate();
  };

  return { proposal, problem, planning: propose.isPending, saving, open, accept, discard };
}
