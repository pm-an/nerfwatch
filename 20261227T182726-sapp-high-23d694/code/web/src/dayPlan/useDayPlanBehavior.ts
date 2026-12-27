import { useIsMutating, useMutation, useQueryClient } from '@tanstack/react-query';
import { useState } from 'react';
import { api, isOutdated } from '../api/client';
import type { BoardResponse, DayPlanResponse } from '../api/schema';
import { reloadHarbour, saveKey } from '../board/boardQueries';
import type { ChartStay } from '../chart/chartModel';

export interface ProposedStay {
  callId: string;
  vessel: string | undefined;
  berth: string;
  arrival: number;
}

interface DayPlanInput {
  board: BoardResponse | undefined;
  /** Loads the board again and fails when that fails. */
  reloadBoard: () => Promise<unknown>;
}

const proposeKey = ['propose'];

export function useDayPlanBehavior({ board, reloadBoard }: DayPlanInput) {
  const queries = useQueryClient();
  const isSaving = useIsMutating({ mutationKey: saveKey }) > 0;
  const [proposal, setProposal] = useState<DayPlanResponse>();

  const accept = useMutation({
    mutationKey: saveKey,
    mutationFn: (plan: DayPlanResponse) => api.saveDayPlan(plan.stays),
    onSuccess: async () => {
      await reloadHarbour(queries);
      setProposal(undefined);
    },
    onError: async (error) => {
      if (isOutdated(error)) {
        await reloadHarbour(queries);
        setProposal(undefined);
      }
    },
  });

  const propose = useMutation({
    mutationKey: proposeKey,
    mutationFn: async () => {
      const plan = await api.proposeDayPlan();
      await reloadBoard();
      return plan;
    },
    onMutate: () => {
      accept.reset();
    },
    onSuccess: setProposal,
  });

  const calls = new Map(board?.calls.map((call) => [call.id, call]));
  const openCalls = board?.calls.filter((call) => call.status === 'Waiting' || call.status === 'NeedsReplan') ?? [];
  const stays = (proposal?.stays ?? [])
    .map((stay): ProposedStay => ({ ...stay, vessel: calls.get(stay.callId)?.vesselName, arrival: Date.parse(stay.arrival) }))
    .sort((a, b) => a.arrival - b.arrival);
  const failure = propose.error ?? accept.error;

  return {
    hasProposal: proposal !== undefined,
    stays,
    leftOut: (proposal?.leftOut ?? []).map((callId) => ({ callId, vessel: calls.get(callId)?.vesselName })),
    chartStays: stays.flatMap((stay): ChartStay[] => {
      const call = calls.get(stay.callId);
      return call ? [{ call, berth: stay.berth, arrival: stay.arrival, isProposed: true }] : [];
    }),
    isPlanning: propose.isPending,
    isSaving,
    canPropose: openCalls.length > 0,
    problem: failure ? (isOutdated(accept.error) ? ('changed' as const) : ('failed' as const)) : undefined,
    propose: () => {
      if (queries.isMutating({ mutationKey: proposeKey }) === 0) {
        propose.mutate();
      }
    },
    accept: () => {
      if (proposal && queries.isMutating({ mutationKey: saveKey }) === 0) {
        propose.reset();
        accept.mutate(proposal);
      }
    },
    discard: () => {
      setProposal(undefined);
      accept.reset();
    },
  };
}
