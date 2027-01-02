import { useMutation } from '@tanstack/react-query';
import { useState } from 'react';
import { ApiProblem, getDayPlan, saveDayPlan } from '../api/client';
import { savingKey, useReloadHarbour, useSaving } from '../api/queries';
import type { BoardResponse, DayPlanStay } from '../api/schema';
import type { Stay } from '../chart/visits';
import { formatMoment } from '../shared/time';

interface Proposal {
  request: DayPlanStay[];
  stays: Stay[];
  leftOut: string[];
}

export type DayPlanProblem = 'changed' | 'failed';
export type DayPlanBehavior = ReturnType<typeof useDayPlanBehavior>;

const nothing: Stay[] = [];

const isOutdated = (error: Error) => error instanceof ApiProblem && (error.status === 409 || error.status === 422);

/** Asks for a proposal first and for the board second, so that the board knows every ship in the proposal. */
async function propose(loadBoard: () => Promise<BoardResponse>): Promise<Proposal> {
  const plan = await getDayPlan();
  const calls = new Map((await loadBoard()).calls.map((call) => [call.id, call]));
  return {
    request: plan.stays,
    stays: plan.stays
      .flatMap((stay): Stay[] => {
        const call = calls.get(stay.callId);
        return call ? [{ call, berth: stay.berth, arrival: Date.parse(stay.arrival), kind: 'proposed' }] : [];
      })
      .sort((left, right) => left.arrival - right.arrival),
    leftOut: plan.leftOut.flatMap((id) => calls.get(id)?.vesselName ?? []),
  };
}

export function useDayPlanBehavior({ loadBoard, hasCalls }: { loadBoard: () => Promise<BoardResponse>; hasCalls: boolean }) {
  const [proposal, setProposal] = useState<Proposal>();
  const [problem, setProblem] = useState<DayPlanProblem>();
  const reload = useReloadHarbour();
  const { isSaving, whenIdle } = useSaving();

  const proposing = useMutation({
    mutationFn: () => propose(loadBoard),
    onMutate: () => {
      setProblem(undefined);
    },
    onSuccess: setProposal,
    onError: () => {
      setProblem('failed');
    },
  });

  const accepting = useMutation({
    mutationKey: savingKey,
    mutationFn: saveDayPlan,
    onMutate: () => {
      setProblem(undefined);
    },
    onSuccess: async () => {
      await reload();
      setProposal(undefined);
    },
    onError: async (error) => {
      if (!isOutdated(error)) {
        setProblem('failed');
        return;
      }

      setProposal(undefined);
      setProblem('changed');
      await reload();
    },
  });

  return {
    isPlanning: proposing.isPending,
    canPlan: hasCalls && !proposing.isPending,
    problem,
    previews: proposal?.stays ?? nothing,
    proposal: proposal && {
      stays: proposal.stays.map(({ call, berth, arrival }) => ({ id: call.id, vessel: call.vesselName, berth, arrival: formatMoment(arrival) })),
      leftOut: proposal.leftOut,
      canAccept: proposal.request.length > 0 && !isSaving,
    },
    onPlan: () => {
      proposing.mutate();
    },
    onAccept: () => {
      if (proposal) {
        whenIdle(() => {
          accepting.mutate(proposal.request);
        });
      }
    },
    onDiscard: () => {
      setProposal(undefined);
      setProblem(undefined);
    },
  };
}
