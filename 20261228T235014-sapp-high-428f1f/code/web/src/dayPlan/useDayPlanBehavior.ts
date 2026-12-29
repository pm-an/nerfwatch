import { useMutation, useQueryClient } from '@tanstack/react-query';
import { useState } from 'react';
import { getDayPlan, isAnswered, saveDayPlan } from '../api/client';
import { boardQuery, savingKey, useReloadHarbour, useSaving } from '../api/queries';
import type { CallResponse, DayPlanResponse, DayPlanStay } from '../api/schema';

type FailureKey = 'dayPlan.changed' | 'dayPlan.failed';

interface Proposal {
  plan: DayPlanResponse;
  calls: Map<string, CallResponse>;
}

function describe({ plan, calls }: Proposal) {
  const nameOf = (callId: string) => calls.get(callId)?.vesselName ?? callId;
  return {
    stays: plan.stays
      .map((stay) => ({ ...stay, arrival: Date.parse(stay.arrival), vesselName: nameOf(stay.callId), call: calls.get(stay.callId) }))
      .sort((one, other) => one.arrival - other.arrival),
    leftOut: plan.leftOut.map((callId) => ({ callId, vesselName: nameOf(callId) })),
  };
}

/** Asks for a plan of all open calls, and saves it as a whole. */
export function useDayPlanBehavior(from: number | undefined) {
  const client = useQueryClient();
  const reload = useReloadHarbour();
  const { isSaving, startSave } = useSaving();
  const [proposal, setProposal] = useState<Proposal | null>(null);
  const [failureKey, setFailureKey] = useState<FailureKey | null>(null);

  const planning = useMutation({
    mutationFn: async (visibleFrom: number) => {
      const plan = await getDayPlan();
      const board = await client.query(boardQuery(visibleFrom));
      return { plan, calls: new Map(board.calls.map((call) => [call.id, call])) };
    },
    onMutate: () => {
      setFailureKey(null);
    },
    onSuccess: setProposal,
    onError: () => {
      setFailureKey('dayPlan.failed');
    },
  });

  const accepting = useMutation({
    mutationKey: savingKey,
    mutationFn: (stays: DayPlanStay[]) => saveDayPlan(stays),
    onMutate: () => {
      setFailureKey(null);
    },
    onSuccess: async () => {
      setProposal(null);
      await reload();
    },
    onError: async (failure) => {
      if (isAnswered(failure, 409, 422)) {
        setProposal(null);
        setFailureKey('dayPlan.changed');
        await reload();
      } else {
        setFailureKey('dayPlan.failed');
      }
    },
  });

  return {
    proposal: proposal ? describe(proposal) : null,
    failureKey,
    isPlanning: planning.isPending,
    isSaving,
    plan: () => {
      if (from !== undefined) {
        planning.mutate(from);
      }
    },
    accept: () => {
      if (proposal) {
        startSave(() => {
          accepting.mutate(proposal.plan.stays);
        });
      }
    },
    discard: () => {
      setProposal(null);
      setFailureKey(null);
    },
  };
}

export type DayPlanModel = ReturnType<typeof useDayPlanBehavior>;
