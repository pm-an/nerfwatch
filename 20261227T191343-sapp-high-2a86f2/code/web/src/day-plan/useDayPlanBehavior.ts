import { useMutation, useQueryClient } from '@tanstack/react-query';
import { useEffect, useRef, useState } from 'react';
import { api, isStatus } from '../api/client';
import { boardKey, boardQuery, suggestionKey } from '../api/queries';
import type { BoardResponse, CallResponse, DayPlanResponse } from '../api/schema';
import type { ChartStay } from '../chart/layout';
import { transitAt } from '../chart/tide';
import { chartId } from '../chart/chartId';
import { useFocusReturn } from '../shared/useFocusReturn';
import { savingKey, useSaving } from '../shared/useSaving';

interface Proposal {
  plan: DayPlanResponse;
  stays: ChartStay[];
  leftOut: string[];
}

function toProposal(plan: DayPlanResponse, board: BoardResponse): Proposal {
  const calls = new Map<string, CallResponse>(board.calls.map((call) => [call.id, call]));
  const nameOf = (id: string) => calls.get(id)?.vesselName ?? id;
  const stays = plan.stays.map((stay) => {
    const arrival = Date.parse(stay.arrival);
    return {
      key: `proposed-${stay.callId}`,
      callId: stay.callId,
      vessel: nameOf(stay.callId),
      berth: stay.berth,
      arrival,
      stayMinutes: calls.get(stay.callId)?.stayMinutes ?? 0,
      transit: transitAt(board.rules, arrival),
      isProposed: true,
    };
  });
  return { plan, stays: stays.toSorted((a, b) => a.arrival - b.arrival), leftOut: plan.leftOut.map(nameOf) };
}

/** Asks for a plan and then loads the board again, so that every ship in the plan has a name. */
function usePropose(onProposal: (proposal: Proposal) => void) {
  const client = useQueryClient();
  return useMutation({
    mutationFn: async (start: number) => {
      const plan = await api.proposeDay();
      const { queryKey } = boardQuery(start);
      await client.refetchQueries({ queryKey, exact: true }, { throwOnError: true });
      const board = client.getQueryData(queryKey);
      if (!board) {
        throw new Error('The board was closed while the day was planned.');
      }
      return toProposal(plan, board);
    },
    onSuccess: onProposal,
  });
}

function useAccept(proposal: Proposal | null, close: () => void) {
  const client = useQueryClient();
  const loadLatest = async () => {
    await Promise.all([client.invalidateQueries({ queryKey: boardKey }), client.invalidateQueries({ queryKey: suggestionKey })]);
    close();
  };
  return useMutation({
    mutationKey: savingKey,
    mutationFn: () => api.saveDay({ stays: proposal?.plan.stays ?? [] }),
    onSuccess: loadLatest,
    onError: async (error) => {
      if (isStatus(error, 409, 422)) {
        await loadLatest();
      }
    },
  });
}

/** Follows the region: into it when it opens, back to the button after a discard, on to the chart after a plan was accepted. */
function useFocusOfRegion(proposal: Proposal | null) {
  const heading = useRef<HTMLHeadingElement>(null);
  const openButton = useRef<HTMLButtonElement>(null);
  const wasOpen = useRef(false);
  useEffect(() => {
    if (proposal) {
      heading.current?.focus();
    } else if (wasOpen.current) {
      const target = openButton.current?.disabled === false ? openButton.current : document.getElementById(chartId);
      target?.focus();
    }
    wasOpen.current = proposal !== null;
  }, [proposal]);
  return { heading, openButton };
}

export function useDayPlanBehavior(from: number | undefined, hasCallsToPlan: boolean) {
  const [proposal, setProposal] = useState<Proposal | null>(null);
  const propose = usePropose(setProposal);
  const accept = useAccept(proposal, () => {
    setProposal(null);
  });
  const { isSaving, startSave } = useSaving();
  const focus = useFocusOfRegion(proposal);
  useFocusReturn(isSaving || propose.isPending);

  const problem = accept.error ?? propose.error;
  return {
    ...focus,
    proposal,
    canPropose: hasCallsToPlan && !propose.isPending,
    isPlanning: propose.isPending,
    isSaving,
    problem: problem && (isStatus(accept.error, 409, 422) ? 'changed' : 'failed'),
    propose: () => {
      if (from !== undefined) {
        accept.reset();
        propose.mutate(from);
      }
    },
    accept: () => {
      startSave(() => {
        propose.reset();
        accept.mutate();
      });
    },
    discard: () => {
      accept.reset();
      propose.reset();
      setProposal(null);
    },
  };
}

export type DayPlan = ReturnType<typeof useDayPlanBehavior>;
