import { useEffect, useRef } from 'react';
import type { Berth, Call } from '../api/client';
import { useSuggestion } from '../api/queries';
import { usePlanForm } from './usePlanForm';
import { useSavePlan } from './useSavePlan';

export function usePlanBehavior(listed: Call, berths: readonly Berth[]) {
  const headingRef = useRef<HTMLHeadingElement>(null);
  // The pressed button was disabled while saving and lost the focus.
  const { call, saving, problem, send } = useSavePlan(listed, () => headingRef.current?.focus());
  const suggestion = useSuggestion(call);
  const slot = suggestion.data?.slot;
  const form = usePlanForm(call, slot, berths, send);

  useEffect(() => {
    headingRef.current?.focus();
  }, []);

  const plan = {
    ...form,
    call,
    saving,
    problem,
    slot,
    suggestionFailed: suggestion.isError,
    retrySuggestion: () => {
      void suggestion.refetch();
    },
    acceptSuggestion: () => {
      if (slot) {
        send(slot);
      }
    },
  };
  return { headingRef, plan };
}

export type PlanBehavior = ReturnType<typeof usePlanBehavior>['plan'];
