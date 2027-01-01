import { useMutation, useQueryClient } from '@tanstack/react-query';
import { useState, type SyntheticEvent } from 'react';
import { ApiError, putPlan, type Berth, type Call, type Rules, type TidePoint } from '../api/client';
import { reloadHarbour, saveKey, useIsSaving, useSuggestion } from '../api/queries';
import { waterWindows } from '../chart/tide';
import { parseTypedTime, toIso, type Period } from '../shared/time';

export interface PlanInput {
  call: Call;
  berths: readonly Berth[];
  tides: readonly TidePoint[];
  rules: readonly Rules[];
  period: Period;
}

export type SaveProblem = { kind: 'rules'; violations: readonly string[] } | { kind: 'conflict' } | { kind: 'failed' };

function problemOf(error: Error): SaveProblem {
  if (error instanceof ApiError && error.status === 422) {
    return { kind: 'rules', violations: error.violations };
  }
  return { kind: error instanceof ApiError && error.status === 409 ? 'conflict' : 'failed' };
}

function useSavePlan(call: Call) {
  const client = useQueryClient();
  return useMutation({
    mutationKey: saveKey,
    mutationFn: (slot: { berth: string; arrival: string }) =>
      putPlan(call.id, { ...slot, expectedRevision: call.revision }),
    onSuccess: () => reloadHarbour(client),
    onError: (error) => (problemOf(error).kind === 'conflict' ? reloadHarbour(client) : undefined),
  });
}

export function usePlanBehavior({ call, berths, tides, rules, period }: PlanInput) {
  const suggestion = useSuggestion(call);
  const save = useSavePlan(call);
  const isSaving = useIsSaving();
  const [berth, setBerth] = useState(call.plannedBerth ?? berths[0]?.code ?? '');
  const [arrival, setArrival] = useState('');
  const [badTime, setBadTime] = useState(false);

  const submit = (event: SyntheticEvent) => {
    event.preventDefault();
    const time = parseTypedTime(arrival);
    setBadTime(time === undefined);
    if (time !== undefined && !isSaving) {
      save.mutate({ berth, arrival: toIso(time) });
    }
  };

  return {
    windows: waterWindows(tides, rules, call.draught, period),
    suggestion: {
      slot: suggestion.data?.slot,
      isLoading: suggestion.isPending,
      isFailed: suggestion.isError,
      retry: () => void suggestion.refetch(),
    },
    form: { berth, setBerth, arrival, setArrival, badTime, submit },
    acceptSuggestion: () => {
      const slot = suggestion.data?.slot;
      if (slot) {
        save.mutate({ berth: slot.berth, arrival: slot.arrival });
      }
    },
    isSaving,
    isSaved: save.isSuccess,
    problem: save.error ? problemOf(save.error) : undefined,
  };
}

export type PlanModel = ReturnType<typeof usePlanBehavior>;
