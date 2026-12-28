import { useIsMutating, useMutation, useQueryClient } from '@tanstack/react-query';
import { useEffect, useRef, useState } from 'react';
import { ApiError, api } from '../api/client';
import { boardQuery, reloadHarbour, saveKey } from '../api/queries';
import type { CallResponse, DayPlanResponse, DayPlanStay } from '../api/schema';

export interface ProposedStay extends DayPlanStay {
  vessel: string;
  stayMinutes: number;
}

export interface Proposal {
  plan: DayPlanResponse;
  stays: ProposedStay[];
  leftOut: { id: string; vessel: string }[];
}

function toProposal(plan: DayPlanResponse, calls: readonly CallResponse[]): Proposal {
  const byId = new Map(calls.map((call) => [call.id, call]));
  return {
    plan,
    stays: plan.stays
      .flatMap((stay) => {
        const call = byId.get(stay.callId);
        return call ? [{ ...stay, vessel: call.vesselName, stayMinutes: call.stayMinutes }] : [];
      })
      .sort((a, b) => Date.parse(a.arrival) - Date.parse(b.arrival)),
    leftOut: plan.leftOut.flatMap((id) => {
      const call = byId.get(id);
      return call ? [{ id, vessel: call.vesselName }] : [];
    }),
  };
}

const harbourChanged = (error: Error) => error instanceof ApiError && (error.status === 409 || error.status === 422);

/** Takes the focus when a proposal appears, and hands it back when it goes. */
function useProposalFocus(shown: boolean) {
  const sectionRef = useRef<HTMLDivElement>(null);
  const headingRef = useRef<HTMLHeadingElement>(null);
  const wasShown = useRef(false);
  useEffect(() => {
    if (shown && !wasShown.current) {
      headingRef.current?.focus();
    } else if (!shown && wasShown.current) {
      sectionRef.current?.focus();
    }

    wasShown.current = shown;
  }, [shown]);
  return { sectionRef, headingRef };
}

function useAcceptProposal(close: () => void) {
  const client = useQueryClient();
  return useMutation({
    mutationKey: saveKey,
    mutationFn: (plan: DayPlanResponse) => api.saveDayPlan({ stays: plan.stays }),
    onSuccess: async () => {
      await reloadHarbour(client);
      close();
    },
    onError: async (error) => {
      if (harbourChanged(error)) {
        close();
        await reloadHarbour(client);
      }
    },
  });
}

function useProposePlan(start: number, show: (proposal: Proposal) => void) {
  const client = useQueryClient();
  return useMutation({
    mutationFn: async () => {
      const plan = await api.dayPlan();
      // Loaded again so that every ship in the proposal has a name.
      const board = await client.query({ ...boardQuery(start), staleTime: 0 });
      return toProposal(plan, board.calls);
    },
    onSuccess: show,
  });
}

export function useDayPlanBehavior(start: number, openCalls: number) {
  const client = useQueryClient();
  const [proposal, setProposal] = useState<Proposal>();
  const saving = useIsMutating({ mutationKey: saveKey }) > 0;
  const accepting = useAcceptProposal(() => {
    setProposal(undefined);
  });
  const proposing = useProposePlan(start, setProposal);
  const changed = accepting.error !== null && harbourChanged(accepting.error);
  const failed = !changed && (accepting.isError || proposing.isError);

  return {
    ...useProposalFocus(proposal !== undefined),
    proposal,
    planning: proposing.isPending,
    saving,
    canPropose: openCalls > 0 && !proposing.isPending,
    failure: changed ? ('changed' as const) : failed ? ('failed' as const) : undefined,
    propose: () => {
      accepting.reset();
      proposing.mutate();
    },
    accept: () => {
      if (proposal && client.isMutating({ mutationKey: saveKey }) === 0) {
        proposing.reset();
        accepting.mutate(proposal.plan);
      }
    },
    discard: () => {
      accepting.reset();
      proposing.reset();
      setProposal(undefined);
    },
  };
}
