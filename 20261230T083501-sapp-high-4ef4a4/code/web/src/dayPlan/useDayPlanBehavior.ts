import { useMutation } from '@tanstack/react-query';
import { useState } from 'react';
import { api, ApiError, type Board, type DayPlan } from '../api/client';
import { saveKey, useReloadHarbour, useSingleSave } from '../api/queries';
import { isWithoutPlan } from '../harbour/period';
import { proposedStays } from '../harbour/stays';

export type DayPlanFailure = 'changed' | 'failed';

const isOutdated = (error: Error) => error instanceof ApiError && (error.status === 409 || error.status === 422);

export function useDayPlanBehavior(board: Board | undefined, onAccepted: (count: number) => void) {
  const [proposal, setProposal] = useState<DayPlan | null>(null);
  const [failure, setFailure] = useState<DayPlanFailure | null>(null);
  const reloadHarbour = useReloadHarbour();
  const { isSaving, saveOnce } = useSingleSave();

  const asking = useMutation({
    mutationFn: async () => {
      const answer = await api.dayPlan();
      await reloadHarbour({ throwOnError: true });
      return answer;
    },
    onSuccess: setProposal,
    onError: () => {
      setFailure('failed');
    },
  });
  const accepting = useMutation({
    mutationKey: saveKey,
    mutationFn: ({ stays }: DayPlan) => api.saveDayPlan({ stays }),
    onSuccess: async (_, { stays }) => {
      await reloadHarbour();
      setProposal(null);
      onAccepted(stays.length);
    },
    onError: async (error) => {
      if (isOutdated(error)) {
        setProposal(null);
        await reloadHarbour();
      }
      setFailure(isOutdated(error) ? 'changed' : 'failed');
    },
  });

  const calls = board?.calls ?? [];
  const stays = proposal && board ? proposedStays(proposal.stays, calls, board.rules) : [];
  return {
    isOpen: proposal !== null,
    stays: stays.toSorted((one, other) => one.arrival - other.arrival),
    leftOut: calls.filter((call) => proposal?.leftOut.includes(call.id)),
    canAccept: stays.length > 0 && !isSaving,
    canAsk: calls.some(isWithoutPlan) && !asking.isPending && !isSaving,
    isAsking: asking.isPending,
    isSaving,
    failure,
    onAsk: () => {
      setFailure(null);
      asking.mutate();
    },
    onAccept: () => {
      if (proposal) {
        saveOnce(() => {
          setFailure(null);
          accepting.mutate(proposal);
        });
      }
    },
    onDiscard: () => {
      setFailure(null);
      setProposal(null);
    },
  };
}

export type DayPlanProps = ReturnType<typeof useDayPlanBehavior>;
