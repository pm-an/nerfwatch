import { useQuery } from '@tanstack/react-query';
import { useState } from 'react';
import { ApiError, planCall } from '../api/client';
import { suggestionQuery } from '../api/queries';
import type { CallResponse, SlotResponse } from '../api/schema';
import { useIsSaving, useSave } from '../api/useSave';
import { chartId } from '../shared/elementIds';
import { formatInput, formatTime, hour, minute, parseInput, toIso } from '../shared/time';
import { useRegionFocus } from '../shared/useRegionFocus';
import { useSavingFocus } from '../shared/useSavingFocus';

export interface PlanProps {
  call: CallResponse;
  berthCodes: string[];
  isOnBoard: boolean;
  /** When the channel is deep enough for this ship, as far as the board shows. */
  windows: { from: string; to: string }[];
  onClose: () => void;
}

export type PlanProblem = { kind: 'violations'; codes: string[] } | { kind: 'conflict' } | { kind: 'failed' };

function readProblem(error: Error | null): PlanProblem | undefined {
  if (!error) {
    return undefined;
  }

  if (error instanceof ApiError && error.status === 409) {
    return { kind: 'conflict' };
  }

  if (error instanceof ApiError && error.status === 422 && error.violations.length > 0) {
    return { kind: 'violations', codes: error.violations };
  }

  return { kind: 'failed' };
}

/** What the form starts with: the present place of a planned ship, otherwise the suggestion. */
function firstChoice(call: CallResponse, slot: SlotResponse | null | undefined, berthCodes: string[]) {
  const isPlanned = call.status === 'Planned';
  const berth = isPlanned ? call.plannedBerth : slot?.berth;
  const arrival = isPlanned ? call.plannedArrival : slot?.arrival;
  return {
    berth: berth ?? call.plannedBerth ?? berthCodes[0] ?? '',
    arrival: formatInput(Date.parse(arrival ?? call.requestedArrival)),
  };
}

export function usePlanBehavior({ call, berthCodes, isOnBoard, windows, onClose }: PlanProps) {
  const [entered, setEntered] = useState<{ berth?: string; arrival?: string }>({});
  const [isTimeWrong, setIsTimeWrong] = useState(false);
  const suggestion = useQuery(suggestionQuery(call.id));
  const save = useSave({
    save: (slot: SlotResponse) => planCall(call.id, { ...slot, expectedRevision: call.revision }),
    onSaved: onClose,
  });
  const isSaving = useIsSaving();
  const heading = useRegionFocus(chartId);
  useSavingFocus(isSaving);

  const slot = suggestion.data?.slot;
  const choice = { ...firstChoice(call, slot, berthCodes), ...entered };

  const saveChoice = () => {
    const arrival = parseInput(choice.arrival);
    setIsTimeWrong(arrival === undefined);
    if (arrival !== undefined) {
      setEntered(choice);
      save.start({ berth: choice.berth, arrival: toIso(arrival) });
    }
  };

  return {
    heading,
    call,
    isOnBoard,
    windows,
    berthCodes,
    choice,
    isTimeWrong,
    isSaving,
    problem: readProblem(save.error),
    requested: formatTime(Date.parse(call.requestedArrival)),
    stayHours: Math.round(((call.stayMinutes * minute) / hour) * 100) / 100,
    present: call.plannedBerth !== null && call.plannedArrival !== null
      ? { berth: call.plannedBerth, arrival: formatTime(Date.parse(call.plannedArrival)) }
      : undefined,
    suggestion: {
      isLoading: suggestion.isPending,
      isFailed: suggestion.isError && !suggestion.data,
      slot: slot && { berth: slot.berth, arrival: formatTime(Date.parse(slot.arrival)) },
    },
    onBerthChange: (berth: string) => {
      setEntered((current) => ({ ...current, berth }));
    },
    onArrivalChange: (arrival: string) => {
      setEntered((current) => ({ ...current, arrival }));
      setIsTimeWrong(false);
    },
    onAccept: () => {
      if (slot) {
        save.start(slot);
      }
    },
    onSave: saveChoice,
    onClose,
  };
}
