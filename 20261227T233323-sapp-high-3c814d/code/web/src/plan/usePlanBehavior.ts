import { useIsMutating, useMutation, useQuery, useQueryClient } from '@tanstack/react-query';
import { useState, type SyntheticEvent } from 'react';
import { ApiError, api } from '../api/client';
import { reloadHarbour, saveKey, suggestionQuery } from '../api/queries';
import type { BoardResponse, CallResponse, SlotResponse } from '../api/schema';
import { movementWindows, toPoints, type Span } from '../harbour/tide';
import { parseArrival } from '../harbour/time';
import { useFocusKept } from '../shared/useFocusKept';

export type PlanFailure = { kind: 'rules'; violations: readonly string[] } | { kind: 'conflict' } | { kind: 'other' };

function failureOf(error: Error): PlanFailure {
  if (error instanceof ApiError && error.status === 422) {
    return { kind: 'rules', violations: error.violations };
  }

  return { kind: error instanceof ApiError && error.status === 409 ? 'conflict' : 'other' };
}

function useSavePlan(call: CallResponse, onSaved: (call: CallResponse) => void) {
  const client = useQueryClient();
  const saving = useIsMutating({ mutationKey: saveKey }) > 0;
  const mutation = useMutation({
    mutationKey: saveKey,
    mutationFn: (slot: SlotResponse) =>
      api.plan(call.id, { berth: slot.berth, arrival: slot.arrival, expectedRevision: call.revision }),
    onSuccess: async (saved) => {
      onSaved(saved);
      await reloadHarbour(client);
    },
    // The new state is loaded before the planner can try again.
    onError: async (error) => {
      if (failureOf(error).kind === 'conflict') {
        await reloadHarbour(client);
      }
    },
  });

  return {
    saving,
    failure: mutation.error ? failureOf(mutation.error) : undefined,
    reset: mutation.reset,
    save: (slot: SlotResponse) => {
      // Asked of the client, so that two presses before the next render cannot both save.
      if (client.isMutating({ mutationKey: saveKey }) === 0) {
        mutation.mutate(slot);
      }
    },
  };
}

export function usePlanBehavior(call: CallResponse, board: BoardResponse, period: Span, onSaved: (call: CallResponse) => void) {
  const [berth, setBerth] = useState(call.plannedBerth ?? board.berths[0]?.code ?? '');
  const [arrival, setArrival] = useState('');
  const [badFormat, setBadFormat] = useState(false);
  const suggestion = useQuery(suggestionQuery(call.id, call.revision));
  const { save, saving, failure, reset } = useSavePlan(call, onSaved);
  const headingRef = useFocusKept<HTMLHeadingElement>(saving);
  const slot = suggestion.data?.slot;

  return {
    headingRef,
    berths: board.berths.map((option) => option.code),
    berth,
    setBerth,
    arrival,
    setArrival,
    badFormat,
    windows: movementWindows(toPoints(board.tides), board.rules, call.draught, period),
    suggestion: {
      slot,
      loading: suggestion.isPending,
      failed: suggestion.isError,
      retry: () => {
        void suggestion.refetch();
      },
    },
    saving,
    failure,
    accept: () => {
      if (slot) {
        save(slot);
      }
    },
    submit: (event: SyntheticEvent) => {
      event.preventDefault();
      const moment = parseArrival(arrival);
      setBadFormat(moment === undefined);
      if (moment === undefined) {
        reset();
      } else {
        save({ berth, arrival: moment });
      }
    },
  };
}
