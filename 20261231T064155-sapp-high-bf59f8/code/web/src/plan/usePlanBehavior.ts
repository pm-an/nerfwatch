import { useMutation, useQuery } from '@tanstack/react-query';
import { useState, type SyntheticEvent } from 'react';
import { api, ApiError, type Board, type Call } from '../api/client';
import { saveKey, suggestionQuery } from '../api/queries';
import { formatMoment, parseTyped, PERIOD } from '../shared/time';
import { useSaving } from '../shared/useSaving';
import { passableWindows } from '../tide/tide';

export type SaveProblem = { kind: 'conflict' | 'failed' } | { kind: 'violations'; codes: readonly string[] };

function problemOf(error: Error | null): SaveProblem | null {
  if (!error) {
    return null;
  }

  if (error instanceof ApiError && error.status === 409) {
    return { kind: 'conflict' };
  }

  if (error instanceof ApiError && error.status === 422 && error.violations.length > 0) {
    return { kind: 'violations', codes: error.violations };
  }

  return { kind: 'failed' };
}

export function usePlanBehavior(call: Call, board: Board, from: number) {
  const { saving, isBusy, reload } = useSaving();
  const suggestion = useQuery(suggestionQuery(call.id));
  const [berth, setBerth] = useState(call.plannedBerth ?? board.berths[0]?.code ?? '');
  const [arrival, setArrival] = useState('');
  const [badTime, setBadTime] = useState(false);
  const mutation = useMutation({
    mutationKey: saveKey,
    mutationFn: (slot: { berth: string; arrival: string }) =>
      api.planCall(call.id, { ...slot, expectedRevision: call.revision }),
    // Also after a refusal: the planner has to see what the harbour looks like now.
    onSettled: reload,
  });

  const save = (slot: { berth: string; arrival: string }) => {
    if (!isBusy()) {
      mutation.mutate(slot);
    }
  };

  const slot = suggestion.data?.slot;
  return {
    berth,
    arrival,
    badTime,
    saving,
    windows: passableWindows(board.tides, board.rules, call.draught, { from, to: from + PERIOD }),
    problem: problemOf(mutation.error),
    suggestion: {
      loading: suggestion.isPending,
      failed: suggestion.isError,
      slot: slot ? { berth: slot.berth, arrival: formatMoment(Date.parse(slot.arrival)) } : null,
      retry: () => {
        void suggestion.refetch();
      },
    },
    setBerth,
    setArrival,
    accept: () => {
      if (slot) {
        setBadTime(false);
        save(slot);
      }
    },
    submit: (event: SyntheticEvent) => {
      event.preventDefault();
      const time = parseTyped(arrival);
      setBadTime(time === null);
      if (time === null) {
        mutation.reset();
      } else {
        save({ berth, arrival: time });
      }
    },
  };
}

export type PlanModel = ReturnType<typeof usePlanBehavior>;
