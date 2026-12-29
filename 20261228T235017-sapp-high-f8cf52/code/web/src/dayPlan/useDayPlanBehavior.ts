import { useMutation, useQueryClient } from '@tanstack/react-query';
import { useState } from 'react';
import { ApiError, getDayPlan, putDayPlan, type DayPlan, type DayPlanStay } from '../api/client';
import { boardKey, reloadHarbour, saveKey, useSaving } from '../api/queries';
import { useRegionFocus } from './useRegionFocus';

const harbourChanged = (error: Error | null) =>
  error instanceof ApiError && (error.status === 409 || error.status === 422);

function useProposalRequests() {
  const client = useQueryClient();
  const [proposal, setProposal] = useState<DayPlan>();
  const propose = useMutation({
    mutationFn: async () => {
      const plan = await getDayPlan();
      // The board is loaded again so that every ship in the proposal has a name.
      await client.refetchQueries({ queryKey: boardKey }, { throwOnError: true });
      return plan;
    },
    onSuccess: setProposal,
  });
  const accept = useMutation({
    mutationKey: saveKey,
    mutationFn: (stays: DayPlanStay[]) => putDayPlan(stays),
    onSuccess: async () => {
      setProposal(undefined);
      await reloadHarbour(client);
    },
    onError: async (error) => {
      if (harbourChanged(error)) {
        setProposal(undefined);
        await reloadHarbour(client);
      }
    },
  });
  return { proposal, setProposal, propose, accept };
}

export function useDayPlanBehavior() {
  const { proposal, setProposal, propose, accept } = useProposalRequests();
  const saving = useSaving();
  const { openRef, headingRef } = useRegionFocus(
    proposal !== undefined,
    propose.isPending || accept.isPending,
    propose.status !== 'idle' || accept.status !== 'idle',
    proposal,
  );

  const dayPlan = {
    proposal,
    saving,
    planning: propose.isPending,
    changed: harbourChanged(accept.error),
    failed: propose.isError || (accept.isError && !harbourChanged(accept.error)),
    plan: () => {
      accept.reset();
      propose.mutate();
    },
    accept: () => {
      if (proposal && !saving) {
        propose.reset();
        accept.mutate(proposal.stays);
      }
    },
    discard: () => {
      setProposal(undefined);
      accept.reset();
      openRef.current?.focus();
    },
  };
  return { openRef, headingRef, dayPlan };
}

export type DayPlanBehavior = ReturnType<typeof useDayPlanBehavior>['dayPlan'];
