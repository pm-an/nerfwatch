import { useIsMutating, useMutation, useQuery, useQueryClient } from '@tanstack/react-query';
import { useEffect, useRef, useState, type SyntheticEvent } from 'react';
import { ApiError, putPlan, type Call } from '../api/client';
import { refreshHarbour, SAVE_KEY, suggestionQuery } from '../api/queries';
import { parseTypedTime } from '../shared/time';

export type SaveProblem = { kind: 'conflict' } | { kind: 'failed' } | { kind: 'rejected'; violations: string[] };

function problemOf(error: Error | null): SaveProblem | null {
  if (error === null) {
    return null;
  }

  if (error instanceof ApiError && error.status === 409) {
    return { kind: 'conflict' };
  }

  return error instanceof ApiError && error.status === 422 ? { kind: 'rejected', violations: error.violations } : { kind: 'failed' };
}

/** Focuses the heading when the panel opens and gives the focus back when it closes. */
export function usePanelFocus(onClose: () => void) {
  const heading = useRef<HTMLHeadingElement>(null);
  const opener = useRef<Element | null>(null);
  useEffect(() => {
    if (document.activeElement !== heading.current) {
      opener.current = document.activeElement;
      heading.current?.focus();
    }
  }, []);
  const close = () => {
    onClose();
    if (opener.current instanceof HTMLElement) {
      opener.current.focus();
    }
  };
  return { heading, close };
}

function useSavePlan(call: Call) {
  const client = useQueryClient();
  const busy = useIsMutating({ mutationKey: SAVE_KEY }) > 0;
  const mutation = useMutation({
    mutationKey: SAVE_KEY,
    mutationFn: ({ berth, arrival }: { berth: string; arrival: string }) =>
      putPlan(call.id, { berth, arrival, expectedRevision: call.revision }),
    // Also after a failure: a conflict has to show the latest state before the next try.
    onSettled: () => refreshHarbour(client),
  });
  const save = (berth: string, arrival: string) => {
    // Asked of the client, not of the rendered state, so that a double click cannot start two saves.
    if (client.isMutating({ mutationKey: SAVE_KEY }) === 0) {
      mutation.mutate({ berth, arrival });
    }
  };
  return { busy, save, problem: problemOf(mutation.error), reset: mutation.reset };
}

export function usePlanBehavior(call: Call, firstBerth: string) {
  const suggestion = useQuery(suggestionQuery(call));
  const [chosenBerth, setBerth] = useState<string | null>(null);
  const [arrival, setArrival] = useState('');
  const [badTime, setBadTime] = useState(false);
  const { busy, save, problem, reset } = useSavePlan(call);
  const slot = suggestion.data?.slot ?? null;
  const berth = chosenBerth ?? call.plannedBerth ?? slot?.berth ?? firstBerth;
  const suggestionState = suggestion.isError ? 'failed' : suggestion.data ? 'ready' : 'loading';

  const acceptSuggestion = () => {
    setBadTime(false);
    if (slot) {
      save(slot.berth, slot.arrival);
    }
  };
  const submit = (event: SyntheticEvent) => {
    event.preventDefault();
    const time = parseTypedTime(arrival);
    setBadTime(time === null);
    if (time === null) {
      reset();
    } else {
      save(berth, new Date(time).toISOString());
    }
  };

  return { berth, arrival, badTime, busy, problem, slot, suggestionState, setBerth, setArrival, acceptSuggestion, submit };
}

export type PlanBehavior = ReturnType<typeof usePlanBehavior>;
