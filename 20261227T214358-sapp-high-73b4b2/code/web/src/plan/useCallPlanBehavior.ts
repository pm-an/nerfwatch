import { useIsMutating, useMutation, useQueryClient } from '@tanstack/react-query';
import { useCallback, useState } from 'react';
import { ApiError } from '../api/client';
import { callKey, planCall, refreshHarbour, SAVE, type Call, type PlanRequest } from '../api/harbour';
import { formatInput, parseInput } from '../shared/time';
import { useSuggestion } from './useSuggestion';

export type SaveProblem = { kind: 'rules'; violations: readonly string[] } | { kind: 'conflict' } | { kind: 'failed' };

function problemOf(error: Error): SaveProblem {
  if (error instanceof ApiError && error.status === 422) {
    return { kind: 'rules', violations: error.violations };
  }

  return error instanceof ApiError && error.status === 409 ? { kind: 'conflict' } : { kind: 'failed' };
}

function useSavePlan(call: Call) {
  const client = useQueryClient();
  const [problem, setProblem] = useState<SaveProblem>();
  const saving = useIsMutating({ mutationKey: SAVE }) > 0;
  const mutation = useMutation({
    mutationKey: SAVE,
    mutationFn: (plan: PlanRequest) => planCall(call.id, plan),
    onMutate: () => {
      setProblem(undefined);
    },
    onSuccess: async (saved) => {
      // The new plan may lie outside the period in view; the saved call keeps the panel up to date.
      client.setQueryData(callKey(saved.id), saved);
      await refreshHarbour(client);
    },
    onError: async (error) => {
      setProblem(problemOf(error));
      if (error instanceof ApiError) {
        await refreshHarbour(client);
      }
    },
  });

  const save = (berth: string, arrival: string) => {
    // Asked of the client itself: a second click can arrive before the buttons are redrawn as disabled.
    if (client.isMutating({ mutationKey: SAVE }) === 0) {
      mutation.mutate({ berth, arrival, expectedRevision: call.revision });
    }
  };

  return { save, saving, problem };
}

export function useCallPlanBehavior(call: Call, firstBerth: string) {
  const [berth, setBerth] = useState(call.plannedBerth ?? firstBerth);
  const [arrival, setArrival] = useState(() => formatInput(Date.parse(call.plannedArrival ?? call.requestedArrival)));
  const [badArrival, setBadArrival] = useState(false);
  const suggestion = useSuggestion(call);
  const { save, saving, problem } = useSavePlan(call);
  // Choosing a call from the chart or a list takes the keyboard to its panel.
  const focusHeading = useCallback((heading: HTMLHeadingElement | null) => {
    heading?.focus();
  }, []);

  const submit = () => {
    const at = parseInput(arrival);
    setBadArrival(at === undefined);
    if (at !== undefined) {
      save(berth, new Date(at).toISOString());
    }
  };

  const accept = () => {
    const slot = suggestion.data?.slot;
    if (slot) {
      save(slot.berth, slot.arrival);
    }
  };

  const retrySuggestion = () => {
    void suggestion.refetch();
  };

  return {
    focusHeading,
    berth,
    setBerth,
    arrival,
    setArrival,
    badArrival,
    submit,
    accept,
    saving,
    problem,
    suggestion: { slot: suggestion.data?.slot, loading: suggestion.isPending, failed: suggestion.isError },
    retrySuggestion,
  };
}
