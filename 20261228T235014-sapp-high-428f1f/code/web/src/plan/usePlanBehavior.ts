import { useMutation, useQuery } from '@tanstack/react-query';
import { useCallback, useState } from 'react';
import { ApiError, isAnswered, savePlan } from '../api/client';
import { savingKey, suggestionQuery, useReloadHarbour, useSaving } from '../api/queries';
import type { BoardResponse, CallResponse, PlanCallRequest } from '../api/schema';
import { passableWindows, toWaters } from '../tide/tide';
import { fromFieldText, toFieldText, type Period } from '../time/time';

export interface PlanInput {
  board: BoardResponse;
  period: Period;
  call: CallResponse;
}

type Entry = Partial<Record<'berth' | 'arrival', string>>;

function describeFailure(error: Error | null) {
  if (!error) {
    return null;
  }
  const violations = error instanceof ApiError ? error.violations : [];
  return { violations, key: isAnswered(error, 409) ? 'plan.conflict' : 'plan.failed' };
}

function usePlanSaving(call: CallResponse, onSaved: () => void) {
  const reload = useReloadHarbour();
  const { isSaving, startSave } = useSaving();
  const { mutate, error } = useMutation({
    mutationKey: savingKey,
    mutationFn: (plan: PlanCallRequest) => savePlan(call.id, plan),
    onSuccess: () => {
      onSaved();
      return reload();
    },
    onError: (failure) => (isAnswered(failure, 409, 422) ? reload() : undefined),
  });
  return {
    isSaving,
    failure: describeFailure(error),
    save: (berth: string, arrival: number) => {
      startSave(() => {
        mutate({ berth, arrival: new Date(arrival).toISOString(), expectedRevision: call.revision });
      });
    },
  };
}

export function usePlanBehavior({ board, period, call }: PlanInput) {
  const [entry, setEntry] = useState<Entry>({});
  const [isBadTime, setIsBadTime] = useState(false);
  const suggestion = useQuery(suggestionQuery(call.id));
  const saving = usePlanSaving(call, () => {
    setEntry({});
  });
  const focusOnOpen = useCallback((title: HTMLElement | null) => {
    title?.focus();
  }, []);

  const slot = suggestion.data?.slot ?? null;
  const current =
    call.plannedBerth !== null && call.plannedArrival !== null ? { berth: call.plannedBerth, arrival: Date.parse(call.plannedArrival) } : null;
  const suggested = slot ? { berth: slot.berth, arrival: Date.parse(slot.arrival) } : null;
  const start = call.status === 'Planned' ? current : suggested;
  const berth = entry.berth ?? start?.berth ?? board.berths[0]?.code ?? '';
  const arrival = entry.arrival ?? (start ? toFieldText(start.arrival) : '');

  return {
    call,
    current,
    suggested,
    berth,
    arrival,
    isBadTime,
    focusOnOpen,
    berthCodes: board.berths.map((option) => option.code),
    windows: passableWindows(toWaters(board.tides), board.rules, call.draught, period),
    isSearching: suggestion.isPending,
    hasNoSuggestion: suggestion.isError,
    isSaving: saving.isSaving,
    failure: saving.failure,
    enterBerth: (value: string) => {
      setEntry({ ...entry, berth: value });
    },
    enterArrival: (value: string) => {
      setEntry({ ...entry, arrival: value });
      setIsBadTime(false);
    },
    acceptSuggestion: () => {
      if (suggested) {
        saving.save(suggested.berth, suggested.arrival);
      }
    },
    saveEntry: () => {
      const time = fromFieldText(arrival);
      setIsBadTime(time === null);
      if (time !== null) {
        setEntry({ berth, arrival });
        saving.save(berth, time);
      }
    },
  };
}

export type PlanModel = Omit<ReturnType<typeof usePlanBehavior>, 'focusOnOpen'>;
