import { useMutation, useQuery, useQueryClient } from '@tanstack/react-query';
import { useState } from 'react';
import { brokenRules, isBrokenRules, isConflict, savePlan } from '../api/client';
import { reloadHarbour, SAVE_KEY, suggestionQuery, useIsSaving } from '../api/queries';
import type { BoardResponse, CallResponse, SlotResponse } from '../api/schema';
import { findPassages, sampleTide, toWaters } from '../tide/tide';
import type { Period } from '../time/period';
import { formatEntry, parseEntry, toIso } from '../time/time';

interface Entry {
  berth?: string;
  arrival?: string;
}

/** What the fields hold until the planner enters something: the present plan, or else the suggestion. */
function proposeEntry(call: CallResponse, suggestion: SlotResponse | undefined, board: BoardResponse): Required<Entry> {
  const planned = call.status === 'Planned' ? { berth: call.plannedBerth, arrival: call.plannedArrival } : undefined;
  return {
    berth: planned?.berth ?? suggestion?.berth ?? board.berths[0]?.code ?? '',
    arrival: formatEntry(Date.parse(planned?.arrival ?? suggestion?.arrival ?? call.requestedArrival)),
  };
}

/** The last known state stays in use while the chosen call is not on the board. */
export function usePlanBehavior(call: CallResponse, board: BoardResponse, period: Period) {
  const client = useQueryClient();
  const isSaving = useIsSaving();
  const suggestion = useQuery(suggestionQuery(call.id));
  const [entry, setEntry] = useState<Entry>({});
  const [isChecked, setIsChecked] = useState(false);

  const saving = useMutation({
    mutationKey: SAVE_KEY,
    mutationFn: (slot: SlotResponse) => savePlan(call.id, { ...slot, expectedRevision: call.revision }),
    onSuccess: async () => {
      setEntry({});
      await reloadHarbour(client);
    },
    onError: async (error) => {
      if (isConflict(error) || isBrokenRules(error)) {
        await reloadHarbour(client);
      }
    },
  });

  const slot = suggestion.data?.slot ?? undefined;
  const { berth, arrival } = { ...proposeEntry(call, slot, board), ...entry };
  const enteredArrival = parseEntry(arrival);

  return {
    passages: findPassages(sampleTide(toWaters(board.tides), period.start, period.end), board.rules, call.draught),
    slot,
    isSearching: suggestion.isPending,
    hasNoSuggestion: suggestion.isError && suggestion.data === undefined,
    berth,
    arrival,
    hasBadTime: isChecked && enteredArrival === undefined,
    isSaving,
    violations: brokenRules(saving.error),
    hasConflict: isConflict(saving.error),
    hasFailed: saving.isError && !isConflict(saving.error) && !isBrokenRules(saving.error),
    enterBerth: (value: string) => {
      setEntry((previous) => ({ ...previous, berth: value }));
    },
    enterArrival: (value: string) => {
      setEntry((previous) => ({ ...previous, arrival: value }));
    },
    acceptSuggestion: () => {
      if (slot) {
        saving.mutate(slot);
      }
    },
    save: () => {
      setIsChecked(true);
      if (enteredArrival === undefined) {
        saving.reset();
      } else {
        saving.mutate({ berth, arrival: toIso(enteredArrival) });
      }
    },
  };
}

export type PlanBehavior = ReturnType<typeof usePlanBehavior>;
