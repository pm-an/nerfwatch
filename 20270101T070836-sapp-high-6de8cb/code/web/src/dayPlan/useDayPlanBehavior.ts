import { useMutation, useQueryClient, type QueryClient } from '@tanstack/react-query';
import { useCallback, useRef, useState } from 'react';
import { ApiError, getDayPlan, putDayPlan, type DayPlanStay } from '../api/client';
import { boardQuery, reloadHarbour, saveKey, useIsSaving } from '../api/queries';
import type { Visit } from '../chart/layout';
import type { Period } from '../shared/time';

export interface Proposal {
  stays: DayPlanStay[];
  visits: Visit[];
  leftOut: { id: string; vessel: string }[];
}

/** The proposal with the names and stays of its ships, which the board loaded after it knows. */
async function propose(client: QueryClient, period: Period): Promise<Proposal> {
  const plan = await getDayPlan();
  const board = await client.query(boardQuery(period.from, period.to));
  const calls = new Map(board.calls.map((call) => [call.id, call]));
  const stays = plan.stays.toSorted((first, second) => Date.parse(first.arrival) - Date.parse(second.arrival));
  return {
    stays,
    visits: stays.map((stay) => ({
      callId: stay.callId,
      vessel: calls.get(stay.callId)?.vesselName ?? stay.callId,
      berth: stay.berth,
      arrival: Date.parse(stay.arrival),
      stayMinutes: calls.get(stay.callId)?.stayMinutes ?? 0,
      kind: 'proposed',
    })),
    leftOut: plan.leftOut.map((id) => ({ id, vessel: calls.get(id)?.vesselName ?? id })),
  };
}

const isOutdated = (error: Error): boolean => error instanceof ApiError && (error.status === 409 || error.status === 422);

type Problem = 'changed' | 'failed';

function useSaveProposal(close: () => void, setProblem: (problem: Problem | undefined) => void) {
  const client = useQueryClient();
  return useMutation({
    mutationKey: saveKey,
    mutationFn: (stays: DayPlanStay[]) => putDayPlan({ stays }),
    onMutate: () => {
      setProblem(undefined);
    },
    onSuccess: async () => {
      await reloadHarbour(client);
      close();
    },
    onError: async (error) => {
      if (!isOutdated(error)) {
        setProblem('failed');
        return;
      }
      close();
      setProblem('changed');
      await reloadHarbour(client);
    },
  });
}

export function useDayPlanBehavior(period: Period) {
  const client = useQueryClient();
  const isSaving = useIsSaving();
  const [proposal, setProposal] = useState<Proposal>();
  const [problem, setProblem] = useState<Problem>();
  const openButton = useRef<HTMLButtonElement | null>(null);
  const keepOpenButton = useCallback((node: HTMLButtonElement | null) => {
    openButton.current = node;
  }, []);

  const close = () => {
    setProposal(undefined);
    openButton.current?.focus();
  };
  const ask = useMutation({
    mutationFn: () => propose(client, period),
    onMutate: () => {
      setProblem(undefined);
    },
    onSuccess: setProposal,
    onError: () => {
      setProblem('failed');
    },
  });
  const save = useSaveProposal(close, setProblem);

  return {
    keepOpenButton,
    proposal,
    problem,
    isAsking: ask.isPending,
    isSaving,
    ask: () => {
      ask.mutate();
    },
    accept: () => {
      if (proposal && !isSaving) {
        save.mutate(proposal.stays);
      }
    },
    discard: close,
  };
}

export type DayPlanModel = Omit<ReturnType<typeof useDayPlanBehavior>, 'keepOpenButton'>;
