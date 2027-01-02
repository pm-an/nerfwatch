import { useMutation } from '@tanstack/react-query';
import { useState } from 'react';
import { ApiProblem, planCall } from '../api/client';
import { savingKey, useReloadHarbour, useSaving, useSuggestion } from '../api/queries';
import type { Berth, CallResponse, SlotResponse } from '../api/schema';
import { formatMoment, parseArrival, toIso, type Span } from '../shared/time';

export interface PlanInput {
  callId: string;
  /** Undefined when the board does not show the call: it is cancelled, or planned outside the period. */
  call: CallResponse | undefined;
  berths: Berth[];
  waterSpans: Span[];
}

export type SaveProblem = { kind: 'conflict' } | { kind: 'failed' } | { kind: 'rules'; violations: string[] };

export type PlanBehavior = ReturnType<typeof usePlanBehavior>;

function describeProblem(error: Error | null): SaveProblem | undefined {
  if (!error) {
    return undefined;
  }

  if (error instanceof ApiProblem && error.status === 409) {
    return { kind: 'conflict' };
  }

  return error instanceof ApiProblem && error.violations.length > 0 ? { kind: 'rules', violations: error.violations } : { kind: 'failed' };
}

export function usePlanBehavior({ callId, call, berths, waterSpans }: PlanInput) {
  const [berthChoice, setBerthChoice] = useState<string>();
  const [arrival, setArrival] = useState('');
  const [isArrivalRefused, setIsArrivalRefused] = useState(false);
  const suggestion = useSuggestion(call?.id);
  const reload = useReloadHarbour();
  const { isSaving, whenIdle } = useSaving();

  const save = useMutation({
    mutationKey: savingKey,
    mutationFn: (place: SlotResponse) => planCall(callId, { ...place, expectedRevision: call?.revision ?? 0 }),
    onSuccess: async () => {
      setBerthChoice(undefined);
      setArrival('');
      await reload();
    },
    onError: (error) => (error instanceof ApiProblem && (error.status === 409 || error.status === 422) ? reload() : undefined),
  });

  const slot = suggestion.data?.slot;
  const berth = berthChoice ?? slot?.berth ?? berths[0]?.code ?? '';
  return {
    call,
    berths,
    berth,
    arrival,
    isArrivalRefused,
    isSaving,
    suggestion: {
      isLoading: suggestion.isPending,
      hasFailed: suggestion.isError && !suggestion.data,
      slot: slot && { berth: slot.berth, arrival: formatMoment(Date.parse(slot.arrival)) },
    },
    waterSpans: waterSpans.map((span) => ({ key: span.from, from: formatMoment(span.from), to: formatMoment(span.to) })),
    plannedArrival: call?.plannedArrival ? formatMoment(Date.parse(call.plannedArrival)) : undefined,
    problem: describeProblem(save.error),
    onBerthChange: setBerthChoice,
    onArrivalChange: (text: string) => {
      setArrival(text);
      setIsArrivalRefused(false);
    },
    onRetrySuggestion: () => {
      void suggestion.refetch();
    },
    onAccept: () => {
      if (slot) {
        whenIdle(() => {
          save.mutate({ berth: slot.berth, arrival: toIso(Date.parse(slot.arrival)) });
        });
      }
    },
    onSave: () => {
      const time = parseArrival(arrival);
      setIsArrivalRefused(time === undefined);
      if (time !== undefined) {
        whenIdle(() => {
          save.mutate({ berth, arrival: time });
        });
      }
    },
  };
}
