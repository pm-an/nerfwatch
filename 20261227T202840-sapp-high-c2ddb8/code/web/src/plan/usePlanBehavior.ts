import { useIsMutating, useMutation, useQuery, useQueryClient } from '@tanstack/react-query';
import { useState } from 'react';
import { ApiError, api, type Berth, type Call, type Slot } from '../api/client';
import { reloadHarbour, SAVING, suggestionQuery } from '../api/queries';
import { formatTyped, parseTyped, toIso } from '../shared/time';

export type PlanProblem = { kind: 'violations'; codes: readonly string[] } | { kind: 'conflict' } | { kind: 'failed' };

/** What the planner entered for one call, and what went wrong with it. */
interface Draft {
  callId: string | null;
  berth: string | null;
  arrival: string | null;
  badTime: boolean;
  problem: PlanProblem | null;
}

interface PlanInput {
  call: Call | null;
  berths: readonly Berth[];
  onSaved: (calls: readonly Call[]) => void;
  onConflict: () => void;
}

const emptyDraft = (callId: string | null): Draft => ({ callId, berth: null, arrival: null, badTime: false, problem: null });

function problemOf(error: Error): PlanProblem {
  if (error instanceof ApiError && error.status === 422) {
    return { kind: 'violations', codes: error.violations };
  }
  return error instanceof ApiError && error.status === 409 ? { kind: 'conflict' } : { kind: 'failed' };
}

/** What was entered for the open call. Opening another call starts afresh. */
function useDraft(call: Call | null) {
  const [stored, setStored] = useState(emptyDraft(null));
  const draft = call && stored.callId !== call.id ? emptyDraft(call.id) : stored;
  return {
    draft,
    change: (changes: Partial<Draft>) => {
      setStored({ ...draft, ...changes });
    },
    /** Changes a draft after an answer, unless the planner has opened another call by then. */
    settle: (callId: string, next: (latest: Draft) => Draft) => {
      setStored((latest) => (latest.callId === callId ? next(latest) : latest));
    },
  };
}

function useSavePlan({ onSaved, onConflict }: PlanInput, settle: ReturnType<typeof useDraft>['settle']) {
  const client = useQueryClient();
  const save = useMutation({
    mutationKey: SAVING,
    mutationFn: ({ target, slot }: { target: Call; slot: Slot }) => api.planCall(target.id, { ...slot, expectedRevision: target.revision }),
    onSuccess: async (saved) => {
      onSaved([saved]);
      await reloadHarbour(client);
      settle(saved.id, () => emptyDraft(saved.id));
    },
    onError: async (error, { target }) => {
      const problem = problemOf(error);
      if (problem.kind === 'conflict') {
        onConflict();
        await reloadHarbour(client);
      }
      settle(target.id, (latest) => ({ ...latest, problem }));
    },
  });
  return { save: save.mutate, isFree: () => client.isMutating({ mutationKey: SAVING }) === 0 };
}

export function usePlanBehavior(input: PlanInput) {
  const { call, berths } = input;
  const isSaving = useIsMutating({ mutationKey: SAVING }) > 0;
  const suggestion = useQuery({ ...suggestionQuery(call?.id ?? ''), enabled: call !== null });
  const { draft, change, settle } = useDraft(call);
  const { save, isFree } = useSavePlan(input, settle);
  const slot = suggestion.data?.slot ?? null;
  const berth = draft.berth ?? call?.plannedBerth ?? berths[0]?.code ?? '';
  const arrival = draft.arrival ?? formatTyped(Date.parse(call?.plannedArrival ?? call?.requestedArrival ?? toIso(0)));

  const send = (chosen: Slot | null) => {
    if (call && chosen && isFree()) {
      change({ berth, arrival, badTime: false, problem: null });
      save({ target: call, slot: chosen });
    }
  };

  return {
    berth,
    arrival,
    badTime: draft.badTime,
    problem: draft.problem,
    isSaving,
    suggestion: {
      slot,
      isLoading: suggestion.isPending,
      hasFailed: suggestion.isError && !suggestion.data,
      retry: () => void suggestion.refetch(),
    },
    chooseBerth: (code: string) => { change({ berth: code }); },
    enterArrival: (text: string) => { change({ arrival: text, badTime: false }); },
    acceptSuggestion: () => { send(slot); },
    saveEntered: () => {
      const moment = parseTyped(arrival);
      if (moment === null) {
        change({ badTime: true });
      } else {
        send({ berth, arrival: toIso(moment) });
      }
    },
  };
}

export type PlanBehavior = ReturnType<typeof usePlanBehavior>;
