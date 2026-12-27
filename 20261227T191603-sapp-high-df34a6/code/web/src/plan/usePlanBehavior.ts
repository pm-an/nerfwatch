import { useMutation, useQuery, useQueryClient } from '@tanstack/react-query';
import { useEffect, useRef, useState } from 'react';
import { ApiError, api } from '../api/client';
import { SAVING, boardQuery, distantCallQuery, suggestionQuery, useRefresh, useSaving } from '../api/queries';
import type { BoardResponse, CallResponse, SlotResponse } from '../api/schema';
import { passableWindows, toWater } from '../chart/water';
import { readFieldText, toFieldText, type Period } from '../shared/time';

export interface PlanInput {
  call: CallResponse;
  board: BoardResponse;
  period: Period;
  takesFocus: boolean;
  onLost: () => void;
  onClose: () => void;
}

type SaveProblem = { kind: 'conflict' | 'failed' } | { kind: 'rejected'; violations: readonly string[] };

function readProblem(error: Error | null): SaveProblem | null {
  if (!error) {
    return null;
  }
  const status = error instanceof ApiError ? error.status : 0;
  if (error instanceof ApiError && status === 422) {
    return { kind: 'rejected', violations: error.violations };
  }
  return { kind: status === 409 ? 'conflict' : 'failed' };
}

/** Tells whether a call that someone else changed can still be planned. */
function useStillExists(callId: string, start: number) {
  const client = useQueryClient();
  return async () => {
    const calls = client.getQueryData(boardQuery(start).queryKey)?.calls ?? [];
    return calls.some((call) => call.id === callId) || (await client.query(distantCallQuery(callId, start))) !== null;
  };
}

export function usePlanBehavior({ call, board, period, takesFocus, onLost, onClose }: PlanInput) {
  const region = useRef<HTMLElement>(null);
  const arrivalField = useRef<HTMLInputElement>(null);
  const [entered, setEntered] = useState<{ berth: string; arrival: string } | null>(null);
  const [isChecked, setIsChecked] = useState(false);
  const refresh = useRefresh();
  const saving = useSaving();
  const stillExists = useStillExists(call.id, period.from);
  const suggestion = useQuery(suggestionQuery(call.id));
  const slot = suggestion.data ?? null;

  useEffect(() => {
    if (takesFocus) {
      region.current?.focus();
    }
  }, [takesFocus]);

  const save = useMutation({
    mutationKey: SAVING,
    mutationFn: ({ berth, arrival }: SlotResponse) => api.plan(call.id, { berth, arrival, expectedRevision: call.revision }),
    onSuccess: async () => {
      setEntered(null);
      setIsChecked(false);
      await refresh();
    },
    onError: async (error) => {
      const problem = readProblem(error);
      if (problem?.kind === 'failed') {
        return;
      }
      await refresh();
      if (problem?.kind === 'conflict' && !(await stillExists().catch(() => true))) {
        onLost();
      }
    },
  });

  const form = entered ?? {
    berth: call.plannedBerth ?? slot?.berth ?? board.berths[0]?.code ?? '',
    arrival: toFieldText(call.plannedArrival ?? slot?.arrival ?? call.requestedArrival),
  };
  const arrival = readFieldText(form.arrival);
  const start = (chosen: SlotResponse) => {
    if (!saving.isBusy()) {
      save.mutate(chosen);
    }
  };

  return {
    region,
    arrivalField,
    call,
    berths: board.berths,
    slot,
    isSearching: suggestion.isPending,
    hasNoSuggestion: suggestion.isError,
    windows: passableWindows(toWater(board.tides), board.rules, call.draught, period),
    form,
    isArrivalWrong: isChecked && arrival === null,
    problem: readProblem(save.error),
    isSaving: saving.isSaving,
    setBerth: (berth: string) => {
      setEntered({ ...form, berth });
    },
    setArrival: (text: string) => {
      setEntered({ ...form, arrival: text });
    },
    searchAgain: () => {
      region.current?.focus();
      void suggestion.refetch();
    },
    accept: () => {
      if (slot) {
        start(slot);
      }
    },
    submit: () => {
      setIsChecked(true);
      if (arrival === null) {
        arrivalField.current?.focus();
      } else {
        start({ berth: form.berth, arrival });
      }
    },
    close: onClose,
  };
}

export type PlanBehavior = ReturnType<typeof usePlanBehavior>;
