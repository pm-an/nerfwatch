import { useMutation, useQueryClient, type QueryClient } from '@tanstack/react-query';
import { useState } from 'react';
import { api, meansHarbourChanged } from '../api/client';
import { boardQuery, reloadHarbour, saveKey } from '../api/queries';
import type { BoardResponse, CallResponse, DayPlanResponse, DayPlanStay } from '../api/schema';
import { useSaving } from '../api/useSaving';
import { needsPlan, type Period } from '../board/period';

export interface ProposedStay extends DayPlanStay {
  call: CallResponse | undefined;
}

interface Proposal {
  stays: ProposedStay[];
  leftOut: { id: string; call: CallResponse | undefined }[];
  cost: number;
}

function withCalls(plan: DayPlanResponse, board: BoardResponse): Proposal {
  const calls = new Map(board.calls.map((call) => [call.id, call]));
  return {
    stays: plan.stays
      .map((stay) => ({ ...stay, call: calls.get(stay.callId) }))
      .sort((one, other) => Date.parse(one.arrival) - Date.parse(other.arrival)),
    leftOut: plan.leftOut.map((id) => ({ id, call: calls.get(id) })),
    cost: plan.cost,
  };
}

function useProposal(client: QueryClient) {
  return useMutation({
    mutationFn: async (visible: Period) => {
      const plan = await api.proposeDay();
      return withCalls(plan, await client.query(boardQuery(visible)));
    },
  });
}

/** Saves a proposal. The harbour is loaded again before the answer counts, except when nothing can have changed. */
function useAcceptance(client: QueryClient) {
  return useMutation({
    mutationKey: saveKey,
    mutationFn: (stays: ProposedStay[]) =>
      api.saveDay(stays.map(({ callId, berth, arrival, expectedRevision }) => ({ callId, berth, arrival, expectedRevision }))),
    onSuccess: () => reloadHarbour(client),
    onError: async (error) => {
      if (meansHarbourChanged(error)) {
        await reloadHarbour(client);
      }
    },
  });
}

/** Planning all waiting calls at once: ask for a proposal, then accept or discard it. */
export function useDayPlanBehavior(period: Period | undefined, board: BoardResponse | undefined) {
  const client = useQueryClient();
  const { isSaving, startSave } = useSaving();
  const [proposal, setProposal] = useState<Proposal | null>(null);
  const [problem, setProblem] = useState<'changed' | 'failed' | null>(null);
  const request = useProposal(client);
  const acceptance = useAcceptance(client);
  const close = (reason: 'changed' | null) => {
    setProposal(null);
    setProblem(reason);
  };
  const fail = (error: Error) => {
    if (meansHarbourChanged(error)) {
      close('changed');
    } else {
      setProblem('failed');
    }
  };

  return {
    proposal,
    problem,
    isPlanning: request.isPending,
    isSaving,
    canPropose: !request.isPending && !isSaving && (board?.calls.some(needsPlan) ?? false),
    propose: () => {
      if (period) {
        setProblem(null);
        request.mutate(period, { onSuccess: setProposal, onError: fail });
      }
    },
    accept: () => {
      if (proposal) {
        startSave(() => {
          setProblem(null);
          acceptance.mutate(proposal.stays, {
            onSuccess: () => {
              close(null);
            },
            onError: fail,
          });
        });
      }
    },
    discard: () => {
      close(null);
    },
  };
}
