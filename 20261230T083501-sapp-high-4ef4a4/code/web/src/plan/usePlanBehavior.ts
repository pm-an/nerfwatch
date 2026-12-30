import { useMutation } from '@tanstack/react-query';
import { type SubmitEvent, useState } from 'react';
import { api, ApiError, type Board, type Call, type Slot } from '../api/client';
import { saveKey, useReloadHarbour, useSingleSave, useSuggestion } from '../api/queries';
import type { Period } from '../harbour/period';
import { movableWindows } from '../harbour/tide';
import { parseEnteredTime } from '../shared/time';

export type SaveFailure = { kind: 'broken'; violations: string[] } | { kind: 'conflict' } | { kind: 'failed' };

function toFailure(error: Error | null): SaveFailure | null {
  if (!error) {
    return null;
  }
  const status = error instanceof ApiError ? error.status : 0;
  if (error instanceof ApiError && status === 422) {
    return { kind: 'broken', violations: error.violations };
  }
  return { kind: status === 409 ? 'conflict' : 'failed' };
}

export interface PlanInput {
  callId: string;
  board: Board;
  period: Period;
  onPlanned: (call: Call) => void;
}

export function usePlanBehavior({ callId, board, period, onPlanned }: PlanInput) {
  const call = board.calls.find((candidate) => candidate.id === callId);
  const [entered, setEntered] = useState({ berth: call?.plannedBerth ?? board.berths[0]?.code ?? '', arrival: '' });
  const [isBadTime, setIsBadTime] = useState(false);
  const reloadHarbour = useReloadHarbour();
  const { isSaving, saveOnce } = useSingleSave();
  const suggestion = useSuggestion(call?.id);
  const saving = useMutation({
    mutationKey: saveKey,
    mutationFn: ({ slot, expectedRevision }: { slot: Slot; expectedRevision: number }) => api.plan(callId, { ...slot, expectedRevision }),
    onSuccess: async (saved) => {
      await reloadHarbour();
      onPlanned(saved);
    },
    onError: (error) => (toFailure(error)?.kind === 'failed' ? undefined : reloadHarbour()),
  });

  const save = (slot: Slot) => {
    if (call) {
      saveOnce(() => {
        saving.mutate({ slot, expectedRevision: call.revision });
      });
    }
  };
  return {
    call,
    berths: board.berths,
    windows: call ? movableWindows(call, board.tides, board.rules, period) : [],
    slot: suggestion.data?.slot,
    hasNoSuggestion: suggestion.isError,
    onSuggestAgain: () => void suggestion.refetch(),
    entered,
    isBadTime,
    isSaving,
    failure: toFailure(saving.error),
    onBerth: (berth: string) => {
      setEntered({ ...entered, berth });
    },
    onArrival: (arrival: string) => {
      setEntered({ ...entered, arrival });
      setIsBadTime(false);
    },
    onAccept: save,
    onSubmit: (event: SubmitEvent) => {
      event.preventDefault();
      const arrival = parseEnteredTime(entered.arrival);
      setIsBadTime(arrival === null);
      if (arrival !== null) {
        save({ berth: entered.berth, arrival: new Date(arrival).toISOString() });
      }
    },
  };
}

export type PlanProps = ReturnType<typeof usePlanBehavior>;
