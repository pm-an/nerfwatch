import { useMutation, useQuery, useQueryClient } from '@tanstack/react-query';
import { useState, type SubmitEvent } from 'react';
import { ApiError, getSuggestion, planCall, type Berth, type Call } from '../api/client';
import { refreshAfterSaving, SAVE_KEY, useSaving } from '../api/queries';
import { useFocusReturn } from '../shared/focus';
import { parseFieldValue, toFieldValue } from '../shared/time';

export type SaveProblem = { kind: 'rejected'; violations: readonly string[] } | { kind: 'conflict' | 'failed' };

interface Slot {
  berth: string;
  arrival: string;
}

function problemOf(error: Error | null): SaveProblem | undefined {
  if (error === null) {
    return undefined;
  }
  if (error instanceof ApiError && error.status === 409) {
    return { kind: 'conflict' };
  }
  return error instanceof ApiError && error.status === 422 && error.violations.length > 0
    ? { kind: 'rejected', violations: error.violations }
    : { kind: 'failed' };
}

function useSavePlan(call: Call) {
  const client = useQueryClient();
  const rememberFocus = useFocusReturn(useSaving());
  const save = useMutation({
    mutationKey: SAVE_KEY,
    mutationFn: (slot: Slot) => planCall(call.id, { ...slot, expectedRevision: call.revision }),
    onSuccess: (saved) => refreshAfterSaving(client, [saved]),
    onError: (error) => (problemOf(error)?.kind === 'conflict' ? refreshAfterSaving(client) : undefined),
  });
  return {
    problem: problemOf(save.error),
    send: (slot: Slot) => {
      // Asked of the client, not of the last render, so that a double click cannot save twice.
      if (client.isMutating({ mutationKey: SAVE_KEY }) === 0) {
        rememberFocus();
        save.mutate(slot);
      }
    },
  };
}

function useSuggestion(call: Call) {
  const query = useQuery({ queryKey: ['suggestion', call.id, call.revision], queryFn: () => getSuggestion(call.id) });
  return {
    loading: query.isPending,
    failed: query.isError,
    slot: query.data?.slot,
    retry: () => {
      void query.refetch();
    },
  };
}

export function usePlanBehavior(call: Call, berths: readonly Berth[]) {
  const saving = useSaving();
  const { problem, send } = useSavePlan(call);
  const suggestion = useSuggestion(call);
  const [berth, setBerth] = useState(call.plannedBerth ?? berths[0]?.code ?? '');
  const [arrival, setArrival] = useState(call.plannedArrival === null ? '' : toFieldValue(call.plannedArrival));
  const [badTime, setBadTime] = useState(false);

  return {
    berth,
    arrival,
    badTime,
    saving,
    problem,
    suggestion,
    setBerth,
    setArrival,
    accept: () => {
      if (suggestion.slot) {
        send({ berth: suggestion.slot.berth, arrival: suggestion.slot.arrival });
      }
    },
    submit: (event: SubmitEvent) => {
      event.preventDefault();
      const typed = parseFieldValue(arrival);
      setBadTime(typed === undefined);
      if (typed !== undefined) {
        send({ berth, arrival: typed });
      }
    },
  };
}

export type PlanBehavior = ReturnType<typeof usePlanBehavior>;
