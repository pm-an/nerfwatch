import { useMutation, useQueryClient, type UseQueryResult } from '@tanstack/react-query';
import { useState, type SyntheticEvent } from 'react';
import { ApiError, isStatus, putPlan, type Call, type Suggestion } from '../api/client';
import { queryKeys, reloadHarbour, useSaving } from '../api/queries';
import { parseArrival, toIso } from '../shared/time';

export type SaveProblem = { kind: 'rejected'; violations: readonly string[] } | { kind: 'conflict' } | { kind: 'failed' };

function problemOf(error: unknown): SaveProblem {
  if (error instanceof ApiError && error.status === 422) {
    return { kind: 'rejected', violations: error.violations };
  }
  return { kind: isStatus(error, 409) ? 'conflict' : 'failed' };
}

interface PlanInput {
  call: Call;
  firstBerth: string;
  suggestion: UseQueryResult<Suggestion>;
  latestRevision: () => number | undefined;
  onSaved: (call: Call) => void;
}

function useSavePlan({ call, latestRevision, onSaved }: PlanInput) {
  const client = useQueryClient();
  // The revision the planner has been shown. A newer one means somebody else got there first.
  const [seen, setSeen] = useState(call.revision);
  return useMutation({
    mutationKey: queryKeys.save,
    mutationFn: (slot: { berth: string; arrival: string }) => putPlan(call.id, { ...slot, expectedRevision: seen }),
    onSuccess: async (saved) => {
      setSeen(saved.revision);
      onSaved(saved);
      await reloadHarbour(client);
    },
    onError: async (error) => {
      if (isStatus(error, 409)) {
        await reloadHarbour(client);
        setSeen((previous) => latestRevision() ?? previous);
      }
    },
  });
}

export function usePlanBehavior(input: PlanInput) {
  const { call, firstBerth, suggestion } = input;
  const mutation = useSavePlan(input);
  const saving = useSaving();
  const [berth, setBerth] = useState(call.plannedBerth ?? firstBerth);
  const [arrival, setArrival] = useState('');
  const [badTime, setBadTime] = useState(false);

  const save = (slot: { berth: string; arrival: string }) => {
    if (!saving) {
      mutation.mutate(slot);
    }
  };

  return {
    berth,
    setBerth,
    arrival,
    setArrival,
    badTime,
    saving,
    submit: (event: SyntheticEvent) => {
      event.preventDefault();
      const time = parseArrival(arrival);
      setBadTime(time === null);
      mutation.reset();
      if (time !== null) {
        save({ berth, arrival: toIso(time) });
      }
    },
    accept: () => {
      const slot = suggestion.data?.slot;
      if (slot) {
        setBadTime(false);
        save({ berth: slot.berth, arrival: slot.arrival });
      }
    },
    problem: mutation.error ? problemOf(mutation.error) : null,
    slot: suggestion.data?.slot,
    suggestionFailed: suggestion.isError,
    retrySuggestion: () => { void suggestion.refetch(); },
  };
}
