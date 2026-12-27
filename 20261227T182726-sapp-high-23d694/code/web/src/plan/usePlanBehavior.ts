import { useIsMutating, useMutation, useQuery, useQueryClient } from '@tanstack/react-query';
import { useState } from 'react';
import { api, ApiError, isConflict, isOutdated } from '../api/client';
import type { BoardResponse, CallResponse } from '../api/schema';
import { boardQuery, reloadHarbour, saveKey, suggestionQuery } from '../board/boardQueries';
import { widePeriod, type Period } from '../board/period';
import { passageWindows, readTides } from '../chart/tide';
import { formatTyped, parseTyped, toIso } from '../time/time';

export type PlanProblem = { kind: 'rules'; codes: readonly string[] } | { kind: 'conflict' } | { kind: 'failed' };

export interface Slot {
  berth: string;
  arrival: number;
}

interface Entry {
  berth: string;
  arrival: string;
}

interface PlanInput {
  callId: string;
  board: BoardResponse;
  period: Period;
}

export function usePlanBehavior({ callId, board, period }: PlanInput) {
  const queries = useQueryClient();
  const isSaving = useIsMutating({ mutationKey: saveKey }) > 0;
  const { call, isSearching } = useCall(callId, board, period);
  const suggestion = useQuery(suggestionQuery(callId));
  const slot = readSlot(suggestion.data?.slot);
  const [entry, setEntry] = useState<Entry>();
  const [isBadTime, setIsBadTime] = useState(false);
  const shown = entry ?? firstEntry(call, slot, board);

  const save = useMutation({
    mutationKey: saveKey,
    mutationFn: ({ berth, arrival, expectedRevision }: Slot & { expectedRevision: number }) =>
      api.plan(callId, { berth, arrival: toIso(arrival), expectedRevision }),
    onSuccess: async () => {
      await reloadHarbour(queries);
      setEntry(undefined);
    },
    onError: async (error) => {
      if (isOutdated(error)) {
        await reloadHarbour(queries);
      }
    },
  });

  const plan = ({ berth, arrival }: Slot) => {
    if (call && queries.isMutating({ mutationKey: saveKey }) === 0) {
      save.mutate({ berth, arrival, expectedRevision: call.revision });
    }
  };

  return {
    call,
    isSearching,
    isSaving,
    slot,
    suggestionState: suggestion.isError ? ('failed' as const) : suggestion.data ? ('ready' as const) : ('loading' as const),
    retrySuggestion: () => {
      void suggestion.refetch();
    },
    windows: call ? passageWindows(readTides(board.tides), board.rules, call.draught, period) : [],
    berths: board.berths.map((berth) => berth.code),
    entry: shown,
    isBadTime,
    problem: save.error ? toProblem(save.error) : undefined,
    changeEntry: (change: Partial<Entry>) => {
      setEntry({ ...shown, ...change });
      setIsBadTime(false);
    },
    acceptSuggestion: () => {
      if (slot) {
        plan(slot);
      }
    },
    saveEntry: () => {
      const arrival = parseTyped(shown.arrival);
      setEntry(shown);
      setIsBadTime(arrival === undefined);
      if (arrival !== undefined) {
        plan({ berth: shown.berth, arrival });
      }
    },
  };
}

/** A planned call that is not in view is not on the board either, so that one is looked up in a wider period. */
function useCall(callId: string, board: BoardResponse, period: Period): { call: CallResponse | undefined; isSearching: boolean } {
  const isChosen = (call: CallResponse) => call.id === callId;
  const inView = board.calls.find(isChosen);
  const wide = useQuery({ ...boardQuery(widePeriod(period)), enabled: inView === undefined });
  return { call: inView ?? wide.data?.calls.find(isChosen), isSearching: inView === undefined && wide.isFetching };
}

function readSlot(slot: { berth: string; arrival: string } | null | undefined): Slot | undefined {
  return slot ? { berth: slot.berth, arrival: Date.parse(slot.arrival) } : undefined;
}

/** What the fields hold until the planner enters something: the plan there is, else the suggestion, else the wish. */
function firstEntry(call: CallResponse | undefined, slot: Slot | undefined, board: BoardResponse): Entry {
  if (call?.status === 'Planned' && call.plannedBerth !== null && call.plannedArrival !== null) {
    return { berth: call.plannedBerth, arrival: formatTyped(Date.parse(call.plannedArrival)) };
  }
  if (slot) {
    return { berth: slot.berth, arrival: formatTyped(slot.arrival) };
  }
  return { berth: board.berths[0]?.code ?? '', arrival: call ? formatTyped(Date.parse(call.requestedArrival)) : '' };
}

function toProblem(error: Error): PlanProblem {
  if (error instanceof ApiError && error.violations.length > 0) {
    return { kind: 'rules', codes: error.violations };
  }
  return { kind: isConflict(error) ? 'conflict' : 'failed' };
}
