import { useMutation, useQueryClient } from '@tanstack/react-query';
import { useState, type SyntheticEvent } from 'react';
import { ApiError, putPlan } from '../api/client';
import { isSaving, refreshHarbour, SAVE_KEY, useSaving, useSuggestion } from '../api/queries';
import type { BoardResponse, CallResponse } from '../api/schema';
import { movableWindows, toPoints } from '../board/tide';
import { parseEntry, PERIOD } from '../time';

export type SaveFailure = { kind: 'violations'; codes: readonly string[] } | { kind: 'conflict' | 'failed' };

function failureOf(error: Error | null): SaveFailure | undefined {
  if (!error) {
    return undefined;
  }
  if (error instanceof ApiError && error.status === 422) {
    return { kind: 'violations', codes: error.violations };
  }
  return { kind: error instanceof ApiError && error.status === 409 ? 'conflict' : 'failed' };
}

function useSave(callId: string) {
  const client = useQueryClient();
  const save = useMutation({
    mutationKey: SAVE_KEY,
    mutationFn: (plan: { berth: string; arrival: string; expectedRevision: number }) => putPlan(callId, plan),
    onSuccess: () => refreshHarbour(client),
    onError: (error) => (error instanceof ApiError && error.status === 409 ? refreshHarbour(client) : undefined),
  });
  const submit = (plan: Parameters<typeof save.mutate>[0]) => {
    if (!isSaving(client)) {
      save.mutate(plan);
    }
  };
  return { save, submit };
}

export function usePlanBehavior(shown: CallResponse, board: BoardResponse, from: number) {
  const { save, submit } = useSave(shown.id);
  // The answer to a save can be newer than the board, for instance when the stay left the period.
  const call = save.data && save.data.revision > shown.revision ? save.data : shown;
  const suggestion = useSuggestion(call);
  const [chosenBerth, setBerth] = useState(call.plannedBerth);
  const [arrival, setArrival] = useState('');
  const [badTime, setBadTime] = useState(false);
  const berth = chosenBerth ?? board.berths[0]?.code ?? '';
  const send = (to: { berth: string; arrival: string }) => {
    submit({ ...to, expectedRevision: call.revision });
  };

  return {
    call,
    berths: board.berths.map((option) => option.code),
    windows: movableWindows(toPoints(board.tides), board.rules, call.draught, { from, to: from + PERIOD }),
    suggestion,
    berth,
    arrival,
    badTime,
    saving: useSaving(),
    saved: save.isSuccess,
    failure: failureOf(save.error),
    setBerth,
    setArrival,
    acceptSuggestion: () => {
      const slot = suggestion.data?.slot;
      if (slot) {
        setBadTime(false);
        send(slot);
      }
    },
    submitForm: (event: SyntheticEvent) => {
      event.preventDefault();
      const time = parseEntry(arrival);
      setBadTime(time === null);
      if (time === null) {
        save.reset();
      } else {
        send({ berth, arrival: time });
      }
    },
  };
}

export type PlanModel = ReturnType<typeof usePlanBehavior>;
