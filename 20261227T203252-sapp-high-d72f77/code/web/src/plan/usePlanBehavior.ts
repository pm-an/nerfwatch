import { useMutation, useMutationState, useQueryClient } from '@tanstack/react-query';
import { useCallback, useState, type SyntheticEvent } from 'react';
import { ApiError, getBoard, planCall, type Board, type Call } from '../api/client';
import { isSaving, queryKeys, refreshHarbour } from '../api/queries';
import { passingWindows, tideCurve } from '../chart/water';
import { day, parseArrival, type Period } from '../time';
import { useSuggestion } from './useSuggestion';

export interface PlanProps {
  call: Call;
  board: Board;
  period: Period;
  onSaved: (call: Call) => void;
  onClose: () => void;
}

export type SaveFailure = { kind: 'conflict' | 'failed' } | { kind: 'rules'; violations: readonly string[] };

const describe = (error: Error): SaveFailure => {
  if (error instanceof ApiError && error.status === 409) {
    return { kind: 'conflict' };
  }
  return error instanceof ApiError && error.status === 422 ? { kind: 'rules', violations: error.violations } : { kind: 'failed' };
};

/** The call as it is now, also when someone else planned it outside the visible period. */
const findLatest = async (call: Call) => {
  const requested = Date.parse(call.requestedArrival);
  const wide = await getBoard(new Date(requested - day).toISOString(), new Date(requested + 30 * day).toISOString());
  return wide.calls.find((candidate) => candidate.id === call.id);
};

const useSave = ({ call, onSaved }: PlanProps) => {
  const client = useQueryClient();
  const mutation = useMutation({
    mutationKey: [...queryKeys.save, call.id],
    mutationFn: (slot: { berth: string; arrival: string }) => planCall(call.id, { ...slot, expectedRevision: call.revision }),
    onSuccess: async (saved) => {
      onSaved(saved);
      await refreshHarbour(client);
    },
    onError: async (error) => {
      if (describe(error).kind !== 'conflict') {
        return;
      }
      await refreshHarbour(client);
      const latest = await findLatest(call).catch(() => undefined);
      if (latest) {
        onSaved(latest);
      }
    },
  });
  const saving = useMutationState({ filters: { mutationKey: queryKeys.save, status: 'pending' } }).length > 0;

  return {
    save: (berth: string, arrival: string) => {
      if (!isSaving(client)) {
        mutation.mutate({ berth, arrival });
      }
    },
    saving,
    failure: mutation.error ? describe(mutation.error) : undefined,
  };
};

/** Takes the keyboard to the panel when it opens, and back where it was when it closes. */
const usePanelFocus = (onClose: () => void) => {
  const [opener] = useState(() => document.activeElement);
  // Stable, so that React calls it only when the heading appears.
  const focusHeading = useCallback((heading: HTMLHeadingElement | null) => heading?.focus(), []);

  const close = () => {
    if (opener instanceof HTMLElement && opener.isConnected) {
      opener.focus();
    }
    onClose();
  };
  return { focusHeading, close };
};

export const usePlanBehavior = (props: PlanProps) => {
  const { call, board, period } = props;
  const [berth, setBerth] = useState(call.plannedBerth ?? board.berths[0]?.code ?? '');
  const [arrival, setArrival] = useState('');
  const [badTime, setBadTime] = useState(false);
  const suggestion = useSuggestion(call);
  const { save, saving, failure } = useSave(props);
  const slot = suggestion.data?.slot ?? undefined;

  return {
    call,
    berths: board.berths,
    windows: passingWindows(tideCurve(board.tides, period), board.rules, call.draught),
    slot,
    suggestionState: suggestion.isError ? ('failed' as const) : suggestion.data ? ('ready' as const) : ('loading' as const),
    retrySuggestion: () => void suggestion.refetch(),
    acceptSuggestion: () => {
      if (slot) {
        save(slot.berth, slot.arrival);
      }
    },
    berth,
    setBerth,
    arrival,
    setArrival,
    badTime,
    submit: (event: SyntheticEvent) => {
      event.preventDefault();
      const parsed = parseArrival(arrival);
      setBadTime(parsed === undefined);
      if (parsed !== undefined) {
        save(berth, parsed);
      }
    },
    saving,
    failure,
    ...usePanelFocus(props.onClose),
  };
};

export type PlanBehavior = ReturnType<typeof usePlanBehavior>;
