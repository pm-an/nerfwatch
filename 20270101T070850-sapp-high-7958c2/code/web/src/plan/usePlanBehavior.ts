import { useIsMutating, useMutation, useQuery, useQueryClient } from '@tanstack/react-query';
import { type RefObject, useEffect, useRef, useState } from 'react';
import { ApiError, getSuggestion, planCall } from '../api/client';
import { refreshInterval, reloadHarbour, saveKey, suggestionKey } from '../api/queries';
import type { BoardResponse, CallResponse } from '../api/schema';
import type { ChartStay } from '../chart/chartModel';
import { passableWindows } from '../chart/tide';
import { formatEntry, parseEntry, type Period } from '../shared/time';

interface Entry {
  callId: string;
  berth: string;
  arrival: string;
  isBadTime: boolean;
}

interface Save {
  callId: string;
  berth: string;
  arrival: string;
  expectedRevision: number;
}

export type PlanProblem = { kind: 'conflict' } | { kind: 'failed' } | { kind: 'broken'; violations: readonly string[] };

function toProblem(error: Error | null): PlanProblem | null {
  if (!error) {
    return null;
  }
  if (error instanceof ApiError && error.status === 409) {
    return { kind: 'conflict' };
  }
  return error instanceof ApiError && error.status === 422 && error.violations.length > 0
    ? { kind: 'broken', violations: error.violations }
    : { kind: 'failed' };
}

interface PlanInput {
  board: BoardResponse | null;
  period: Period | null;
  /** Null while no call is chosen, and when the chosen one is not on the board. */
  call: CallResponse | null;
  selectedId: string | undefined;
  /** Takes the focus when a save removed the call from the board. */
  chartRef: RefObject<HTMLElement | null>;
}

export function usePlanBehavior({ board, period, call, selectedId, chartRef }: PlanInput) {
  const client = useQueryClient();
  const isSaving = useIsMutating({ mutationKey: saveKey }) > 0;
  const regionRef = useRef<HTMLElement>(null);
  const shouldFocus = useRef(false);
  const [entry, setEntry] = useState<Entry | null>(null);
  const callId = call?.id;

  const suggestion = useQuery({
    queryKey: suggestionKey(call?.id ?? '', call?.revision ?? 0),
    queryFn: ({ signal }) => getSuggestion(call?.id ?? '', signal),
    enabled: call !== null,
    refetchInterval: refreshInterval,
  });
  const save = useMutation({
    mutationKey: saveKey,
    mutationFn: ({ callId: id, ...plan }: Save) => planCall(id, plan),
    onSuccess: async () => {
      await reloadHarbour(client);
      setEntry(null);
    },
    onError: async (error) => {
      if (error instanceof ApiError && error.status === 409) {
        await reloadHarbour(client);
      }
    },
  });

  useEffect(() => {
    if (callId !== undefined && shouldFocus.current) {
      shouldFocus.current = false;
      regionRef.current?.focus();
    }
  }, [callId]);
  useEffect(() => {
    const isFocusLost = document.activeElement === document.body;
    if (isFocusLost && (save.isSuccess || save.isError)) {
      (regionRef.current ?? chartRef.current)?.focus();
    }
  }, [save.isSuccess, save.isError, chartRef]);

  const current: Entry | null =
    call &&
    (entry?.callId === call.id
      ? entry
      : {
          callId: call.id,
          berth: call.plannedBerth ?? board?.berths[0]?.code ?? '',
          arrival: call.plannedArrival === null ? '' : formatEntry(Date.parse(call.plannedArrival)),
          isBadTime: false,
        });

  const submit = (berth: string, arrival: string) => {
    if (call && !isSaving) {
      save.mutate({ callId: call.id, berth, arrival, expectedRevision: call.revision });
    }
  };
  const slot = suggestion.data?.slot ?? null;
  const preview: ChartStay | null =
    call && slot && call.status !== 'Planned'
      ? { callId: call.id, vesselName: call.vesselName, berth: slot.berth, arrival: Date.parse(slot.arrival), minutes: call.stayMinutes, isProposed: true }
      : null;

  return {
    call,
    entry: current,
    slot,
    preview,
    isSaving,
    isSearching: suggestion.isPending,
    isSuggestionFailed: suggestion.isError,
    problem: save.variables?.callId === selectedId ? toProblem(save.error) : null,
    windows: board && period && call ? passableWindows(board.tides, board.rules, call.draught, period) : [],
    berths: board?.berths ?? [],
    regionRef,
    /** Moves the focus to the region as soon as the next call is open. */
    focusNext: () => {
      shouldFocus.current = true;
    },
    change: (change: Partial<Pick<Entry, 'berth' | 'arrival'>>) => {
      if (current) {
        setEntry({ ...current, ...change, isBadTime: false });
      }
    },
    acceptSuggestion: () => {
      if (slot) {
        submit(slot.berth, slot.arrival);
      }
    },
    saveEntry: () => {
      if (!current) {
        return;
      }
      const arrival = parseEntry(current.arrival);
      if (arrival === null) {
        setEntry({ ...current, isBadTime: true });
      } else {
        submit(current.berth, new Date(arrival).toISOString());
      }
    },
  };
}

export type PlanBehavior = ReturnType<typeof usePlanBehavior>;
