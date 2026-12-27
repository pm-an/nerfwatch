import { useIsMutating, useMutation, useQuery, useQueryClient } from '@tanstack/react-query';
import { useState } from 'react';
import { isRefusedWith, savePlan } from '../api/client';
import { refreshHarbour, saveKey, suggestionQuery } from '../api/harbourQueries';
import type { BoardResponse, CallResponse, SlotResponse } from '../api/schema';
import { readTime, writeTime } from '../shared/time';

export type SaveProblem = { kind: 'broken'; violations: string[] } | { kind: 'conflict' } | { kind: 'failed' };

export function usePlanBehavior(call: CallResponse, board: BoardResponse) {
  const client = useQueryClient();
  const suggestion = useQuery(suggestionQuery(call.id));
  const [berth, setBerth] = useState(call.plannedBerth ?? board.berths[0]?.code ?? '');
  const [arrival, setArrival] = useState(writeTime(Date.parse(call.plannedArrival ?? call.requestedArrival)));
  const [isArrivalUnreadable, setArrivalUnreadable] = useState(false);

  const save = useMutation({
    mutationKey: [...saveKey, call.id],
    mutationFn: (slot: SlotResponse) => savePlan(call.id, { ...slot, expectedRevision: call.revision }),
    onSuccess: () => refreshHarbour(client),
    // A conflict stays pending until the new revision is here, so that saving again works.
    onError: (error) => (isRefusedWith(error, 409) ? refreshHarbour(client) : undefined),
  });

  const saveSlot = (slot: SlotResponse) => {
    if (client.isMutating({ mutationKey: saveKey }) === 0) {
      save.mutate(slot);
    }
  };

  return {
    call,
    berths: board.berths.map(({ code }) => code),
    suggestion: suggestion.data,
    isSuggestionMissing: suggestion.isError && !suggestion.data,
    retrySuggestion: () => {
      void suggestion.refetch();
    },
    form: { berth, arrival, isArrivalUnreadable },
    changeBerth: setBerth,
    changeArrival: (text: string) => {
      setArrival(text);
      setArrivalUnreadable(false);
    },
    problem: save.error ? describe(save.error) : undefined,
    isSaving: useIsMutating({ mutationKey: saveKey }) > 0,
    acceptSuggestion: () => {
      if (suggestion.data?.slot) {
        saveSlot(suggestion.data.slot);
      }
    },
    saveForm: () => {
      const time = readTime(arrival);
      setArrivalUnreadable(time === undefined);
      if (time !== undefined) {
        saveSlot({ berth, arrival: new Date(time).toISOString() });
      }
    },
  };
}

function describe(error: Error): SaveProblem {
  if (isRefusedWith(error, 422)) {
    return { kind: 'broken', violations: error.violations };
  }
  return { kind: isRefusedWith(error, 409) ? 'conflict' : 'failed' };
}
