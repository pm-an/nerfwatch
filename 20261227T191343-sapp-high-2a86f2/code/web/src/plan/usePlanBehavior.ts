import { useMutation, useQuery, useQueryClient } from '@tanstack/react-query';
import { useEffect, useRef, useState } from 'react';
import { api, isStatus } from '../api/client';
import { boardKey, suggestionKey, suggestionQuery } from '../api/queries';
import type { BoardResponse, CallResponse } from '../api/schema';
import { passableSpans, toWater } from '../chart/tide';
import { formatEntry, parseEntry, periodEnd, toIso } from '../shared/time';
import { savingKey, useSaving } from '../shared/useSaving';
import { useFocusReturn } from '../shared/useFocusReturn';

export interface PlanInput {
  callId: string;
  /** The call as the board knows it, or nothing when it is not on the board. */
  call: CallResponse | undefined;
  board: BoardResponse;
  from: number;
  /** Whether the planner just chose the call, so that the focus follows. A link leaves the focus alone. */
  isOpenedByPlanner: boolean;
  remember: (call: CallResponse | undefined) => void;
  close: () => void;
}

interface Slot {
  berth: string;
  arrival: string;
}

export type PlanProblem = { kind: 'rules'; violations: readonly string[] } | { kind: 'conflict' } | { kind: 'failed' };

function toProblem(error: Error | null): PlanProblem | undefined {
  if (!error) {
    return undefined;
  }
  if (isStatus(error, 422)) {
    return { kind: 'rules', violations: error.violations };
  }
  return { kind: isStatus(error, 409) ? 'conflict' : 'failed' };
}

function useSavePlan({ callId, call, remember }: PlanInput) {
  const client = useQueryClient();
  const loadLatest = () =>
    Promise.all([client.invalidateQueries({ queryKey: boardKey }), client.invalidateQueries({ queryKey: suggestionKey })]);
  return useMutation({
    mutationKey: savingKey,
    mutationFn: ({ berth, arrival }: Slot) => api.planCall(callId, { berth, arrival, expectedRevision: call?.revision ?? 0 }),
    onSuccess: async (saved) => {
      remember(saved);
      await loadLatest();
    },
    onError: async (error) => {
      if (isStatus(error, 409, 422)) {
        remember(undefined);
        await loadLatest();
      }
    },
  });
}

function useFocusOnOpen(isWanted: boolean) {
  const heading = useRef<HTMLHeadingElement>(null);
  useEffect(() => {
    if (isWanted) {
      heading.current?.focus();
    }
  }, [isWanted]);
  return heading;
}

export function usePlanBehavior(input: PlanInput) {
  const { callId, call, board, from, isOpenedByPlanner, close } = input;
  const suggestion = useQuery({ ...suggestionQuery(callId), enabled: call !== undefined });
  const [entered, setEntered] = useState<{ berth?: string; arrival?: string }>({});
  const [isChecked, setIsChecked] = useState(false);
  const save = useSavePlan(input);
  const { isSaving, startSave } = useSaving();
  useFocusReturn(isSaving);

  const slot = suggestion.data?.slot;
  const start = call?.plannedArrival ?? slot?.arrival ?? call?.requestedArrival;
  const berth = entered.berth ?? call?.plannedBerth ?? slot?.berth ?? board.berths[0]?.code ?? '';
  const arrival = entered.arrival ?? (start ? formatEntry(Date.parse(start)) : '');
  const arrivalTime = parseEntry(arrival);

  return {
    heading: useFocusOnOpen(isOpenedByPlanner),
    call,
    berths: board.berths,
    windows: call ? passableSpans(call, toWater(board.tides), board.rules, { from, to: periodEnd(from) }) : [],
    suggestion: { slot, isLoading: suggestion.isPending, isFailed: suggestion.isError && !suggestion.isFetching },
    retrySuggestion: () => void suggestion.refetch(),
    berth,
    arrival,
    isBadTime: isChecked && arrivalTime === null,
    enterBerth: (value: string) => {
      setEntered((last) => ({ ...last, berth: value }));
    },
    enterArrival: (value: string) => {
      setEntered((last) => ({ ...last, arrival: value }));
    },
    problem: toProblem(save.error),
    isSaving,
    acceptSuggestion: () => {
      if (slot) {
        startSave(() => {
          save.mutate(slot);
        });
      }
    },
    saveEntry: () => {
      setIsChecked(true);
      if (arrivalTime !== null) {
        startSave(() => {
          save.mutate({ berth, arrival: toIso(arrivalTime) });
        });
      }
    },
    close,
  };
}

export type PlanViewProps = ReturnType<typeof usePlanBehavior>;
