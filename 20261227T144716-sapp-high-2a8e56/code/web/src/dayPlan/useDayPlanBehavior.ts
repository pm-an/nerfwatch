import { useMutation, useQueryClient } from '@tanstack/react-query';
import { useState } from 'react';
import { getDayPlan, saveDayPlan } from '../api/client';
import { reloadBoard } from '../api/queries';
import type { CallResponse, DayPlanResponse, DayPlanStay } from '../api/schema';
import { isOutdated, useIsSaving, useSave } from '../api/useSave';
import type { Placement } from '../chart/chartModel';
import { formatTime } from '../shared/time';

function placementsOf(proposal: DayPlanResponse | undefined, calls: CallResponse[]): Placement[] {
  return (proposal?.stays ?? []).flatMap((stay) => {
    const call = calls.find((candidate) => candidate.id === stay.callId);
    return call ? [{ call, berth: stay.berth, arrival: Date.parse(stay.arrival), kind: 'proposed' as const }] : [];
  });
}

export function useDayPlanBehavior(calls: CallResponse[]) {
  const client = useQueryClient();
  const [proposal, setProposal] = useState<DayPlanResponse>();
  const [problem, setProblem] = useState<'changed' | 'failed'>();
  const propose = useMutation({
    networkMode: 'always',
    mutationFn: async () => {
      const plan = await getDayPlan();
      await reloadBoard(client);
      return plan;
    },
    onMutate: () => {
      setProblem(undefined);
    },
    onSuccess: setProposal,
    onError: () => {
      setProblem('failed');
    },
  });
  const accept = useSave({
    save: (stays: DayPlanStay[]) => saveDayPlan({ stays }),
    onSaved: () => {
      setProposal(undefined);
    },
    onRefused: (error) => {
      const hasChanged = isOutdated(error);
      setProblem(hasChanged ? 'changed' : 'failed');
      if (hasChanged) {
        setProposal(undefined);
      }
    },
  });
  const isSaving = useIsSaving();
  const nameOf = (callId: string) => calls.find((call) => call.id === callId)?.vesselName ?? callId;
  const stays = [...(proposal?.stays ?? [])].sort((one, other) => Date.parse(one.arrival) - Date.parse(other.arrival));

  return {
    placements: placementsOf(proposal, calls),
    problem,
    isPlanning: propose.isPending,
    canPlan: calls.some((call) => call.status !== 'Planned') && !propose.isPending && !isSaving,
    onPlan: () => {
      propose.mutate();
    },
    region: proposal && {
      stays: stays.map((stay) => ({
        id: stay.callId,
        vessel: nameOf(stay.callId),
        berth: stay.berth,
        arrival: formatTime(Date.parse(stay.arrival)),
      })),
      leftOut: proposal.leftOut.map((id) => ({ id, vessel: nameOf(id) })),
      isSaving,
      onAccept: () => {
        setProblem(undefined);
        accept.start(proposal.stays);
      },
      onDiscard: () => {
        setProposal(undefined);
        setProblem(undefined);
      },
    },
  };
}
