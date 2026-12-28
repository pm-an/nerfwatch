import { useIsMutating, useMutation, useQuery, useQueryClient } from '@tanstack/react-query';
import { useEffect, useRef, useState } from 'react';
import { ApiError, savePlan } from '../api/client';
import { reloadHarbour, savingKey, suggestionQuery } from '../api/queries';
import type { CallResponse, SlotResponse } from '../api/schema';
import { parseArrival } from '../shared/time';

const conflict = 409;
const brokenRules = 422;

export type PlanProblem = { kind: 'broken'; violations: readonly string[] } | { kind: 'conflict' } | { kind: 'failed' };

interface PlanOptions {
  callId: string;
  /** The call as the board shows it now, or nothing when it is no longer there. */
  call: CallResponse | undefined;
  onSaved: () => void;
}

export function usePlanBehavior({ callId, call, onSaved }: PlanOptions) {
  const client = useQueryClient();
  const titleRef = useFocusOnChoice();
  const suggestion = useQuery(suggestionQuery(callId));
  const [berth, setBerth] = useState<string>();
  const [arrival, setArrival] = useState('');
  const [hasBadTime, setHasBadTime] = useState(false);
  const isSaving = useIsMutating({ mutationKey: savingKey }) > 0;
  const save = useSavePlan(callId, () => {
    // Without a title the planner has already gone on to another ship.
    if (titleRef.current) {
      onSaved();
    }
  });

  const submit = (slot: SlotResponse) => {
    if (call && client.isMutating({ mutationKey: savingKey }) === 0) {
      save.mutate({ slot, revision: call.revision });
    }
  };

  return {
    titleRef,
    suggestion: {
      slot: suggestion.data?.slot,
      isLoading: suggestion.isPending,
      hasFailed: suggestion.isError,
      retry: () => {
        void suggestion.refetch();
      },
    },
    form: { berth, arrival, hasBadTime, setBerth, setArrival },
    isSaving,
    problem: save.error ? problemOf(save.error) : null,
    acceptSuggestion: () => {
      if (suggestion.data?.slot) {
        submit(suggestion.data.slot);
      }
    },
    saveOwn: (chosenBerth: string) => {
      const time = parseArrival(arrival.trim());
      setHasBadTime(time === null);
      if (time !== null) {
        submit({ berth: chosenBerth, arrival: time });
      }
    },
  };
}

function useSavePlan(callId: string, onSaved: () => void) {
  const client = useQueryClient();
  return useMutation({
    mutationKey: savingKey,
    mutationFn: ({ slot, revision }: { slot: SlotResponse; revision: number }) =>
      savePlan(callId, { ...slot, expectedRevision: revision }),
    onSuccess: async () => {
      onSaved();
      await reloadHarbour(client);
    },
    onError: async (error) => {
      if (problemOf(error).kind !== 'failed') {
        await reloadHarbour(client);
      }
    },
  });
}

/** Takes the keyboard to the panel when it opens after a click, but not when the page opens with it. */
function useFocusOnChoice() {
  const titleRef = useRef<HTMLHeadingElement>(null);
  useEffect(() => {
    if (document.activeElement !== document.body) {
      titleRef.current?.focus();
    }
  }, []);
  return titleRef;
}

function problemOf(error: Error): PlanProblem {
  if (error instanceof ApiError && error.status === conflict) {
    return { kind: 'conflict' };
  }
  return error instanceof ApiError && error.status === brokenRules
    ? { kind: 'broken', violations: error.violations }
    : { kind: 'failed' };
}
