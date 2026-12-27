import { useMutation, useQuery, useQueryClient } from '@tanstack/react-query';
import { useState, type SyntheticEvent } from 'react';
import { api, ApiError, meansHarbourChanged } from '../api/client';
import { reloadHarbour, saveKey, suggestionQuery } from '../api/queries';
import type { BoardResponse, CallResponse, PlanCallRequest, SlotResponse } from '../api/schema';
import { useSaving } from '../api/useSaving';
import { formatInput, parseInput } from '../shared/time';

interface Draft {
  callId?: string | undefined;
  berth?: string;
  arrival?: string;
  hasBadTime?: boolean;
}

type Problem = { kind: 'rules'; violations: string[] } | { kind: 'conflict' | 'failed' };

function problemOf(error: Error | null): Problem | null {
  if (!error) {
    return null;
  }
  if (error instanceof ApiError && error.breaksRules) {
    return { kind: 'rules', violations: error.violations };
  }
  return { kind: error instanceof ApiError && error.isConflict ? 'conflict' : 'failed' };
}

function startingPoint(call: CallResponse, slot: SlotResponse | null | undefined, berths: string[]) {
  const planned = call.plannedBerth !== null && call.plannedArrival !== null ? { berth: call.plannedBerth, arrival: call.plannedArrival } : null;
  const best = call.status === 'Planned' ? (planned ?? slot) : (slot ?? planned);
  return best ?? { berth: berths[0] ?? '', arrival: call.requestedArrival };
}

function useSave(onSaved: () => void) {
  const client = useQueryClient();
  return useMutation({
    mutationKey: saveKey,
    mutationFn: ({ id, plan }: { id: string; plan: PlanCallRequest }) => api.plan(id, plan),
    onSuccess: async () => {
      onSaved();
      await reloadHarbour(client);
    },
    onError: async (error) => {
      if (meansHarbourChanged(error)) {
        await reloadHarbour(client);
      }
    },
  });
}

/** What the planner entered for this call, over what the plan or the suggestion offers. */
function usePlanForm(call: CallResponse | undefined, slot: SlotResponse | null | undefined, berths: string[]) {
  const [latestDraft, setDraft] = useState<Draft>({});
  const draft = call && latestDraft.callId === call.id ? latestDraft : {};
  const start = call && startingPoint(call, slot, berths);
  const values = {
    berth: draft.berth ?? start?.berth ?? '',
    arrival: draft.arrival ?? (start ? formatInput(start.arrival) : ''),
    hasBadTime: draft.hasBadTime ?? false,
  };
  const edit = (change: Draft) => {
    setDraft({ ...draft, hasBadTime: false, ...change, callId: call?.id });
  };
  const clear = () => {
    setDraft({});
  };
  /** The arrival as a moment, or null after marking a time that cannot be read. */
  const readArrival = () => {
    const { berth, arrival: typed } = values;
    const arrival = parseInput(typed);
    edit({ berth, arrival: typed, hasBadTime: arrival === null });
    return arrival;
  };
  return { values, edit, clear, readArrival };
}

function useSuggestion(call: CallResponse | undefined) {
  const { data, isError, isPending, refetch } = useQuery({ ...suggestionQuery(call?.id ?? ''), enabled: call !== undefined });
  const suggestionState = isError ? ('failed' as const) : isPending ? ('loading' as const) : ('ready' as const);
  return { slot: data?.slot, suggestionState, lookAgain: () => void refetch() };
}

/** Planning one call: the suggestion, the form and saving. */
export function usePlanBehavior(callId: string | undefined, board: BoardResponse | undefined) {
  const { isSaving, startSave } = useSaving();
  const save = useSave(() => {
    form.clear();
  });

  // A call that was just planned outside the visible period is not on the board, but its answer still is the latest state.
  const saved = save.data?.id === callId ? save.data : undefined;
  const call = board?.calls.find((candidate) => candidate.id === callId) ?? saved;
  const suggestion = useSuggestion(call);
  const { slot } = suggestion;
  const berths = (board?.berths ?? []).map((berth) => berth.code);
  const form = usePlanForm(call, slot, berths);

  const send = (berth: string, arrival: string) => {
    if (call) {
      startSave(() => {
        save.mutate({ id: call.id, plan: { berth, arrival, expectedRevision: call.revision } });
      });
    }
  };

  return {
    call,
    isMissing: callId !== undefined && board !== undefined && call === undefined,
    berths,
    ...suggestion,
    form: form.values,
    edit: form.edit,
    problem: save.variables?.id === callId ? problemOf(save.error) : null,
    isSaving,
    acceptSuggestion: () => {
      if (slot) {
        send(slot.berth, slot.arrival);
      }
    },
    submit: (event: SyntheticEvent) => {
      event.preventDefault();
      const arrival = form.readArrival();
      if (arrival !== null) {
        send(form.values.berth, arrival);
      }
    },
    forget: () => {
      form.clear();
      save.reset();
    },
  };
}
