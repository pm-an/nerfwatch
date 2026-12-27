import { useIsMutating, useMutation, useQuery, useQueryClient } from '@tanstack/react-query';
import { useRef } from 'react';
import { ApiError, harbourApi, isConflict } from '../api/harbourApi';
import type { CallResponse, DayPlanResponse } from '../api/schema';
import { boardQuery, isOpen, reloadHarbour, SAVING, useSingleSave } from '../harbour/queries';
import { useFocusOnOpen } from '../shared/useFocusOnOpen';

const PROPOSAL = ['day-plan'];

export interface ProposedStay {
  callId: string;
  /** Undefined when someone took the call off the board between the proposal and the board. */
  vessel: string | undefined;
  berth: string;
  arrival: number;
  stayMinutes: number;
}

function isOutdated(error: Error): boolean {
  return isConflict(error) || (error instanceof ApiError && error.status === 422);
}

function describe(plan: DayPlanResponse, calls: readonly CallResponse[]) {
  const callOf = (id: string) => calls.find((call) => call.id === id);
  return {
    plan,
    stays: plan.stays
      .map(({ callId, berth, arrival }): ProposedStay => ({
        callId,
        berth,
        arrival: Date.parse(arrival),
        vessel: callOf(callId)?.vesselName,
        stayMinutes: callOf(callId)?.stayMinutes ?? 0,
      }))
      .sort((one, other) => one.arrival - other.arrival),
    leftOut: plan.leftOut.map((id) => ({ callId: id, vessel: callOf(id)?.vesselName })),
  };
}

/** @param from the start of the visible period, or null while the board has none yet */
export function useDayPlanBehavior(from: number | null) {
  const client = useQueryClient();
  const saveOnce = useSingleSave();
  const isSaving = useIsMutating({ mutationKey: SAVING }) > 0;
  const board = useQuery({ ...boardQuery(from ?? 0), enabled: false });
  const proposal = useQuery({
    queryKey: PROPOSAL,
    enabled: false,
    queryFn: async () => {
      const plan = await harbourApi.proposeDayPlan();
      const { calls } = await client.query(boardQuery(from ?? 0));
      return describe(plan, calls);
    },
  });
  const discard = () => { void client.resetQueries({ queryKey: PROPOSAL }); };
  const reloadAndClose = async () => {
    await reloadHarbour(client);
    discard();
  };
  const accept = useMutation({
    mutationKey: SAVING,
    mutationFn: ({ stays }: DayPlanResponse) => harbourApi.saveDayPlan({ stays }),
    onSuccess: reloadAndClose,
    onError: (error) => (isOutdated(error) ? reloadAndClose() : undefined),
  });
  const failure = accept.error ?? proposal.error;
  const { data } = proposal;
  return {
    proposal: data,
    isPlanning: proposal.isFetching,
    canPlan: board.data?.calls.some(isOpen) === true && !proposal.isFetching && !isSaving,
    notice: failure === null ? null : isOutdated(failure) ? ('changed' as const) : ('failed' as const),
    canAccept: data !== undefined && data.stays.length > 0 && !isSaving && !proposal.isFetching,
    canDiscard: !isSaving,
    ask: () => {
      accept.reset();
      void proposal.refetch();
    },
    accept: () => {
      if (data) {
        saveOnce(() => { accept.mutate(data.plan); });
      }
    },
    discard,
  };
}

export type DayPlanBehavior = ReturnType<typeof useDayPlanBehavior>;

export function useDayPlanPanelBehavior() {
  const heading = useRef<HTMLHeadingElement>(null);
  useFocusOnOpen(heading);
  return { heading };
}
