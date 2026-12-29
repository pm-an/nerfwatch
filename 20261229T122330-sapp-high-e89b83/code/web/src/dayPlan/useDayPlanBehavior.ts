import { useMutation, useQueryClient } from '@tanstack/react-query';
import { useState } from 'react';
import { getDayPlan, isBrokenRules, isConflict, saveDayPlan } from '../api/client';
import { reloadHarbour, SAVE_KEY, useIsSaving } from '../api/queries';
import type { DayPlanResponse } from '../api/schema';

export function useDayPlanBehavior() {
  const client = useQueryClient();
  const [proposal, setProposal] = useState<DayPlanResponse>();
  const isSaving = useIsSaving();

  const planning = useMutation({
    mutationFn: async () => {
      const plan = await getDayPlan();
      await reloadHarbour(client);
      return plan;
    },
    onSuccess: setProposal,
  });

  const saving = useMutation({
    mutationKey: SAVE_KEY,
    mutationFn: saveDayPlan,
    onSuccess: async () => {
      setProposal(undefined);
      await reloadHarbour(client);
    },
    onError: async (error) => {
      if (isConflict(error) || isBrokenRules(error)) {
        setProposal(undefined);
        await reloadHarbour(client);
      }
    },
  });

  const harbourChanged = isConflict(saving.error) || isBrokenRules(saving.error);

  return {
    proposal,
    isPlanning: planning.isPending,
    isSaving,
    harbourChanged,
    hasFailed: planning.isError || (saving.isError && !harbourChanged),
    propose: () => {
      saving.reset();
      planning.mutate();
    },
    accept: () => {
      if (proposal) {
        planning.reset();
        saving.mutate({ stays: proposal.stays });
      }
    },
    discard: () => {
      planning.reset();
      saving.reset();
      setProposal(undefined);
    },
  };
}

export type DayPlanBehavior = ReturnType<typeof useDayPlanBehavior>;
