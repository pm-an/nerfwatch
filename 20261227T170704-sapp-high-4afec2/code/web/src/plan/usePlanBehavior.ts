import { useIsMutating, useMutation, useQuery, useQueryClient } from '@tanstack/react-query';
import { useRef, useState, type RefObject } from 'react';
import { ApiError, harbourApi, isConflict } from '../api/harbourApi';
import type { BoardResponse, CallResponse, SlotResponse } from '../api/schema';
import { reloadHarbour, SAVING, savingCall, suggestionQuery, useSingleSave } from '../harbour/queries';
import { passableSpans, type TimeSpan } from '../harbour/tide';
import { useFocusOnOpen } from '../shared/useFocusOnOpen';
import { parseArrival } from '../time/time';

type SaveFailure = { kind: 'conflict' } | { kind: 'failed' } | { kind: 'broken'; violations: readonly string[] };

function failureOf(error: Error): SaveFailure {
  if (isConflict(error)) {
    return { kind: 'conflict' };
  }
  return error instanceof ApiError && error.status === 422 && error.violations.length > 0
    ? { kind: 'broken', violations: error.violations }
    : { kind: 'failed' };
}

/** What the planner entered. The berth follows the plan or the suggestion until the planner picks one. */
interface Draft {
  berth?: string;
  arrival: string;
}

function firstBerth(call: CallResponse, board: BoardResponse, slot: SlotResponse | null | undefined): string {
  const ownBerth = call.status === 'Planned' ? call.plannedBerth : null;
  return ownBerth ?? slot?.berth ?? board.berths[0]?.code ?? '';
}

function useSave(call: CallResponse, heading: RefObject<HTMLHeadingElement | null>, onSaved: () => void) {
  const client = useQueryClient();
  return useMutation({
    mutationKey: savingCall(call.id),
    mutationFn: (slot: SlotResponse) => harbourApi.planCall(call.id, { ...slot, expectedRevision: call.revision }),
    onSuccess: async () => {
      await reloadHarbour(client);
      onSaved();
    },
    onError: (error) => (isConflict(error) ? reloadHarbour(client) : undefined),
    onSettled: () => {
      // The button that was pressed is disabled during the save and loses the focus by that.
      if (document.activeElement === document.body) {
        heading.current?.focus();
      }
    },
  });
}

export function usePlanBehavior(call: CallResponse, board: BoardResponse, period: TimeSpan) {
  const saveOnce = useSingleSave();
  const heading = useRef<HTMLHeadingElement>(null);
  const [draft, setDraft] = useState<Draft>({ arrival: '' });
  const [hasBadTime, setHasBadTime] = useState(false);
  const suggestion = useQuery(suggestionQuery(call.id));
  const isSaving = useIsMutating({ mutationKey: SAVING }) > 0;
  const save = useSave(call, heading, () => { setDraft({ arrival: '' }); });
  useFocusOnOpen(heading);

  const slot = suggestion.data?.slot;
  const berth = draft.berth ?? firstBerth(call, board, slot);
  const saveSlot = (chosen: SlotResponse) => {
    setHasBadTime(false);
    saveOnce(() => { save.mutate(chosen); });
  };
  return {
    heading,
    call,
    berths: board.berths.map(({ code }) => code),
    passable: passableSpans(call, board.tides, board.rules, period),
    slot,
    hasSuggestionFailed: suggestion.isError,
    isSaving,
    failure: save.error ? failureOf(save.error) : null,
    berth,
    arrival: draft.arrival,
    hasBadTime,
    retrySuggestion: () => { void suggestion.refetch(); },
    acceptSuggestion: () => {
      if (slot) {
        saveSlot(slot);
      }
    },
    changeBerth: (value: string) => { setDraft({ ...draft, berth: value }); },
    changeArrival: (value: string) => {
      setDraft({ ...draft, arrival: value });
      setHasBadTime(false);
    },
    submit: () => {
      const arrival = parseArrival(draft.arrival);
      if (arrival === null) {
        setHasBadTime(true);
      } else {
        saveSlot({ berth, arrival });
      }
    },
  };
}

export type PlanBehavior = ReturnType<typeof usePlanBehavior>;
