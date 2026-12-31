import { useIsMutating, useMutation, useQuery, useQueryClient } from '@tanstack/react-query';
import { useEffect, useRef, useState } from 'react';
import { ApiError, isConflict } from '../api/client';
import { refreshHarbour, savePlan, saveKeyOf, SAVE_KEY, suggestionQuery } from '../api/harbour';
import type { BoardResponse, CallResponse, SlotResponse } from '../api/schema';
import { moveWindows } from '../chart/tide';
import { parseFieldText, toFieldText, toIso } from '../shared/time';

interface Entries {
  berth: string;
  arrival: string;
}

export interface PlanPanelProps {
  call: CallResponse;
  board: BoardResponse;
  from: Date;
  onClose: () => void;
}

export function usePlanBehavior({ call, board, from, onClose }: PlanPanelProps) {
  const client = useQueryClient();
  const isSaving = useIsMutating({ mutationKey: SAVE_KEY }) > 0;
  const suggestion = useQuery(suggestionQuery(call.id));
  const slot = suggestion.data?.slot;
  const { readPlan, reset, ...form } = usePlanEntries(proposedEntries(call, board, slot));
  const title = useFocusedTitle();
  const save = useSavePlan(call, reset);

  function submit(plan: SlotResponse | null | undefined) {
    if (plan && client.isMutating({ mutationKey: SAVE_KEY }) === 0) {
      save.mutate(plan);
    }
  }

  return {
    call,
    berths: board.berths,
    slot,
    isSearching: suggestion.isPending,
    isSuggestionFailed: suggestion.isError,
    searchAgain: () => void suggestion.refetch(),
    windows: moveWindows(board.tides, board.rules, call.draught, from),
    ...form,
    isSaving,
    isSaved: save.isSuccess && !form.isEdited,
    problem: save.error ? readProblem(save.error) : undefined,
    title,
    acceptSuggestion: () => {
      submit(slot);
    },
    saveEntries: () => {
      submit(readPlan());
    },
    close: onClose,
  };
}

/** The berth and time in the form: the proposed ones until the planner enters or sends something. */
function usePlanEntries(proposed: Entries) {
  const [entered, setEntered] = useState<Entries>();
  const [isBadTime, setIsBadTime] = useState(false);
  const arrivalField = useRef<HTMLInputElement>(null);
  const entries = entered ?? proposed;

  function enter(change: Partial<Entries>) {
    setEntered({ ...entries, ...change });
    setIsBadTime(false);
  }

  return {
    entries,
    isEdited: entered !== undefined,
    isBadTime,
    arrivalField,
    enterBerth: (berth: string) => {
      enter({ berth });
    },
    enterArrival: (arrival: string) => {
      enter({ arrival });
    },
    readPlan: (): SlotResponse | undefined => {
      setEntered(entries);
      const arrival = parseFieldText(entries.arrival);
      setIsBadTime(!arrival);
      if (!arrival) {
        arrivalField.current?.focus();
      }
      return arrival && { berth: entries.berth, arrival: toIso(arrival) };
    },
    reset: () => {
      setEntered(undefined);
      setIsBadTime(false);
    },
  };
}

/** Goes on until the new state is on the board, so that the next save is based on it. */
function useSavePlan(call: CallResponse, onSaved: () => void) {
  const client = useQueryClient();
  return useMutation({
    mutationKey: saveKeyOf(call.id),
    mutationFn: (plan: SlotResponse) => savePlan(call.id, { ...plan, expectedRevision: call.revision }),
    onSuccess: async () => {
      await refreshHarbour(client);
      onSaved();
    },
    onError: async (error) => {
      if (isConflict(error)) {
        await refreshHarbour(client);
      }
    },
  });
}

/** A reader who chose a ship goes on in its plan. A page that opens with one leaves the focus at the top. */
function useFocusedTitle() {
  const title = useRef<HTMLHeadingElement>(null);
  useEffect(() => {
    if (document.activeElement !== document.body) {
      title.current?.focus();
    }
  }, []);
  return title;
}

function proposedEntries(call: CallResponse, board: BoardResponse, slot: SlotResponse | null | undefined): Entries {
  const arrival = call.plannedArrival ?? slot?.arrival;
  return {
    berth: call.plannedBerth ?? slot?.berth ?? board.berths[0]?.code ?? '',
    arrival: arrival === undefined ? '' : toFieldText(new Date(arrival)),
  };
}

function readProblem(error: Error): { kind: 'conflict' | 'failed' } | { kind: 'broken'; codes: readonly string[] } {
  if (isConflict(error)) {
    return { kind: 'conflict' };
  }
  return error instanceof ApiError && error.status === 422 ? { kind: 'broken', codes: error.violations } : { kind: 'failed' };
}
