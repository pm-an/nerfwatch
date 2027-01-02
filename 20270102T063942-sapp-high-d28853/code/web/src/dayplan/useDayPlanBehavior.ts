import { useMutation, useQueryClient } from '@tanstack/react-query';
import { useRef, useState } from 'react';
import { getDayPlan, isStatus, putDayPlan, type Board, type DayPlan, type DayPlanStay } from '../api/client';
import { queryKeys, reloadHarbour, useSaving } from '../api/queries';
import type { Stay } from '../chart/model';

export interface Proposal {
  stays: DayPlanStay[];
  drawn: Stay[];
  leftOut: { id: string; vessel: string }[];
}

/** Puts names to the ids of a plan, from a harbour read after the plan was made. */
function toProposal(plan: DayPlan, board: Board): Proposal {
  const calls = new Map(board.calls.map((call) => [call.id, call]));
  const drawn = plan.stays.flatMap((stay): Stay[] => {
    const call = calls.get(stay.callId);
    return call
      ? [{ callId: call.id, vessel: call.vesselName, berth: stay.berth, arrival: Date.parse(stay.arrival), stayMinutes: call.stayMinutes, kind: 'proposed' }]
      : [];
  });
  return {
    stays: plan.stays,
    drawn: drawn.sort((a, b) => a.arrival - b.arrival),
    leftOut: plan.leftOut.map((id) => ({ id, vessel: calls.get(id)?.vesselName ?? id })),
  };
}

type Problem = 'changed' | 'failed' | null;

/** Saves a proposal. When the harbour has changed since it was made, the proposal is of no more use. */
function useAcceptPlan(close: () => void, setProblem: (problem: Problem) => void, onSaved: () => void) {
  const client = useQueryClient();
  return useMutation({
    mutationKey: queryKeys.save,
    mutationFn: putDayPlan,
    onMutate: () => { setProblem(null); },
    onSuccess: async () => {
      await reloadHarbour(client);
      onSaved();
      close();
    },
    onError: async (error) => {
      const changed = isStatus(error, 409, 422);
      setProblem(changed ? 'changed' : 'failed');
      if (changed) {
        close();
        await reloadHarbour(client);
      }
    },
  });
}

export function useDayPlanBehavior(reloadBoard: () => Promise<Board>) {
  const saving = useSaving();
  const [proposal, setProposal] = useState<Proposal | null>(null);
  const [problem, setProblem] = useState<Problem>(null);
  const [accepted, setAccepted] = useState(0);
  const opener = useRef<Element | null>(null);

  const close = () => {
    setProposal(null);
    if (opener.current instanceof HTMLElement) {
      opener.current.focus();
    }
  };
  const propose = useMutation({
    mutationFn: async () => {
      const plan = await getDayPlan();
      return toProposal(plan, await reloadBoard());
    },
    onMutate: () => { setProblem(null); },
    onSuccess: setProposal,
    onError: () => { setProblem('failed'); },
  });
  const accept = useAcceptPlan(close, setProblem, () => { setAccepted((count) => count + 1); });

  return {
    proposal,
    problem,
    accepted,
    saving,
    planning: propose.isPending,
    open: () => {
      opener.current = document.activeElement;
      propose.mutate();
    },
    accept: () => { if (proposal && !saving) { accept.mutate(proposal.stays); } },
    discard: () => {
      setProblem(null);
      close();
    },
  };
}
