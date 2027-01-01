import { useIsMutating, useMutation, useQueryClient, type QueryKey } from '@tanstack/react-query';
import { useEffect, useRef, useState } from 'react';
import { ApiError, getDayPlan, saveDayPlan } from '../api/client';
import { reloadHarbour, saveKey } from '../api/queries';
import type { BoardResponse } from '../api/schema';
import { describeProposal, type Proposal } from './proposal';

const isChanged = (error: Error) => error instanceof ApiError && (error.status === 409 || error.status === 422);

interface DayPlanInput {
  boardKey: QueryKey;
  /** Called after the region has closed, because the focus would be lost with it. */
  onClosed: () => void;
}

export function useDayPlanBehavior({ boardKey, onClosed }: DayPlanInput) {
  const client = useQueryClient();
  const isSaving = useIsMutating({ mutationKey: saveKey }) > 0;
  const regionRef = useRef<HTMLElement>(null);
  const [proposal, setProposal] = useState<Proposal | null>(null);

  const ask = useMutation({
    mutationFn: async () => {
      const answer = await getDayPlan();
      await client.refetchQueries({ queryKey: boardKey, exact: true }, { throwOnError: true });
      const board = client.getQueryData<BoardResponse>(boardKey);
      if (!board) {
        throw new Error('The board has no data.');
      }
      return describeProposal(answer, board);
    },
    onSuccess: setProposal,
  });
  const close = () => {
    setProposal(null);
    onClosed();
  };
  const accept = useMutation({
    mutationKey: saveKey,
    mutationFn: (accepted: Proposal) => saveDayPlan({ stays: accepted.sent }),
    onSuccess: async () => {
      await reloadHarbour(client);
      close();
    },
    onError: async (error) => {
      if (isChanged(error)) {
        await reloadHarbour(client);
        close();
      }
    },
  });

  useEffect(() => {
    if (proposal) {
      regionRef.current?.focus();
    }
  }, [proposal]);

  const error = ask.error ?? accept.error;
  return {
    proposal,
    isPlanning: ask.isPending,
    isSaving,
    problem: error ? (error === accept.error && isChanged(error) ? ('changed' as const) : ('failed' as const)) : null,
    regionRef,
    open: () => {
      accept.reset();
      ask.mutate();
    },
    accept: () => {
      if (proposal && !isSaving) {
        ask.reset();
        accept.mutate(proposal);
      }
    },
    discard: () => {
      ask.reset();
      accept.reset();
      close();
    },
  };
}
