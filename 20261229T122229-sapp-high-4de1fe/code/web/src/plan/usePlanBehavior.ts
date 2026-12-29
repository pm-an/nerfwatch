import { useMutation, useQueryClient } from '@tanstack/react-query';
import { useState, type SyntheticEvent } from 'react';
import { api, ApiError, type Berth, type Board, type Call, type Slot } from '../api/client';
import { reloadHarbour, saveKey, useIsSaving } from '../api/queries';
import { formatEntry, parseEntry, parseTime, PERIOD, toIso } from '../shared/time';
import { movingWindows, toTides, type Interval } from '../shared/water';

export interface Suggestion {
  /** Undefined while it loads or after it failed, null when nothing fits. */
  slot: Slot | null | undefined;
  failed: boolean;
  retry: () => void;
}

export interface PlanProps {
  call: Call;
  /** The call has left the board since it was chosen. */
  gone: boolean;
  board: Board;
  from: number;
  suggestion: Suggestion;
  onSaved: (saved: Call) => void;
  onClose: () => void;
}

export type SaveProblem = { kind: 'rules'; codes: readonly string[] } | { kind: 'conflict' } | { kind: 'failed' };

function problemOf(error: Error | null): SaveProblem | undefined {
  if (!error) {
    return undefined;
  }
  if (error instanceof ApiError && error.status === 422) {
    return { kind: 'rules', codes: error.violations };
  }
  return error instanceof ApiError && error.status === 409 ? { kind: 'conflict' } : { kind: 'failed' };
}

function useSavePlan(call: Call, onSaved: (saved: Call) => void) {
  const client = useQueryClient();
  return useMutation({
    mutationKey: saveKey,
    mutationFn: (slot: Slot) => api.planCall(call.id, { ...slot, expectedRevision: call.revision }),
    onSuccess: (saved) => {
      // Remembered here, because a saved time outside the period takes the call off the next board.
      onSaved(saved);
      return reloadHarbour(client);
    },
    onError: (error) => (problemOf(error)?.kind === 'conflict' ? reloadHarbour(client) : undefined),
  });
}

function usePlanForm(call: Call, berths: readonly Berth[], suggested: string | undefined, save: (slot: Slot) => void) {
  const [chosenBerth, setBerth] = useState(call.plannedBerth);
  const [arrival, setArrival] = useState(() => {
    const planned = parseTime(call.plannedArrival ?? undefined);
    return planned === undefined ? '' : formatEntry(planned);
  });
  const [badTime, setBadTime] = useState(false);
  const berth = chosenBerth ?? suggested ?? berths[0]?.code ?? '';

  const submit = (event: SyntheticEvent) => {
    event.preventDefault();
    const time = parseEntry(arrival);
    setBadTime(time === undefined);
    if (time !== undefined) {
      save({ berth, arrival: toIso(time) });
    }
  };
  return { berth, setBerth, arrival, setArrival, badTime, submit };
}

export function usePlanBehavior({ call, gone, board, from, suggestion, onSaved, onClose }: PlanProps) {
  const saving = useIsSaving();
  const mutation = useSavePlan(call, onSaved);
  const save = (slot: Slot) => {
    if (!saving) {
      mutation.mutate(slot);
    }
  };
  const form = usePlanForm(call, board.berths, suggestion.slot?.berth, save);
  const windows: Interval[] = movingWindows(toTides(board.tides), board.rules, call.draught, { from, to: from + PERIOD });
  const planned = parseTime(call.plannedArrival ?? undefined);

  return {
    call,
    gone,
    berths: board.berths,
    suggestion,
    accept: () => {
      if (suggestion.slot) {
        save(suggestion.slot);
      }
    },
    form,
    windows,
    planned,
    saving,
    pending: mutation.isPending,
    problem: problemOf(mutation.error),
    onClose,
  };
}

export type PlanModel = ReturnType<typeof usePlanBehavior>;
