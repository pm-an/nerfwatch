import { keepPreviousData, useQuery } from '@tanstack/react-query';
import { useNavigate, useSearch } from '@tanstack/react-router';
import { useState } from 'react';
import type { Call, Slot } from '../api/client';
import { boardQuery, useSuggestion } from '../api/queries';
import type { Visit } from '../chart/layout';
import { DAY, startOfDay, toIso, type Period } from '../shared/time';

const SHOWN = 2 * DAY;

const isOpen = (call: Call): boolean => call.status === 'Waiting' || call.status === 'NeedsReplan';

const periodFrom = (from: number): Period => ({ from, to: from + SHOWN });

function timeIn(text: string | undefined): number | undefined {
  const time = text === undefined ? NaN : Date.parse(text);
  return Number.isNaN(time) ? undefined : time;
}

function defaultFrom(calls: readonly Call[], today: number): number {
  const requested = calls.filter(isOpen).map((call) => Date.parse(call.requestedArrival));
  return requested.length === 0 ? today : startOfDay(Math.min(...requested));
}

/** The period from the URL, or a default that is chosen once and then stays. */
function useShownBoard(chosenFrom: number | undefined) {
  const [today] = useState(() => startOfDay(Date.now()));
  const [pinned, setPinned] = useState<number>();
  const first = useQuery({
    ...boardQuery(today, today + SHOWN),
    enabled: chosenFrom === undefined && pinned === undefined,
  });
  if (chosenFrom === undefined && pinned === undefined && first.data) {
    setPinned(defaultFrom(first.data.calls, today));
  }
  const from = chosenFrom ?? pinned;
  const period = periodFrom(from ?? today);
  const shown = useQuery({
    ...boardQuery(period.from, period.to),
    enabled: from !== undefined,
    placeholderData: keepPreviousData,
  });
  const failed = from === undefined ? first : shown;
  return { period, data: shown.data, isFailed: failed.isError, retry: () => void failed.refetch() };
}

/** A chosen call may be planned outside the period; it is then looked for in the weeks around it. */
function useChosenCall(id: string | undefined, calls: readonly Call[] | undefined, period: Period) {
  const shown = calls?.find((call) => call.id === id);
  const isElsewhere = id !== undefined && calls !== undefined && !shown;
  const around = useQuery({
    ...boardQuery(period.from - 7 * DAY, period.from + 24 * DAY),
    enabled: isElsewhere,
  });
  const call = shown ?? around.data?.calls.find((candidate) => candidate.id === id);
  return { call, isGone: isElsewhere && !call && !around.isPending };
}

function previewOf(call: Call | undefined, slot: Slot | null | undefined): Visit[] {
  if (!call || !slot) {
    return [];
  }
  const arrival = Date.parse(slot.arrival);
  const isSaved =
    call.status === 'Planned' && call.plannedBerth === slot.berth && Date.parse(call.plannedArrival ?? '') === arrival;
  return isSaved
    ? []
    : [
        {
          callId: call.id,
          vessel: call.vesselName,
          berth: slot.berth,
          arrival,
          stayMinutes: call.stayMinutes,
          kind: 'suggested',
        },
      ];
}

export function useBoardBehavior() {
  const search = useSearch({ from: '/' });
  const navigate = useNavigate({ from: '/' });
  const board = useShownBoard(timeIn(search.from));
  const chosen = useChosenCall(search.call, board.data?.calls, board.period);
  const suggestion = useSuggestion(chosen.call);
  const byRequest = (board.data?.calls ?? []).toSorted(
    (first, second) => Date.parse(first.requestedArrival) - Date.parse(second.requestedArrival),
  );

  return {
    ...board,
    waiting: byRequest.filter((call) => call.status === 'Waiting'),
    toReplan: byRequest.filter((call) => call.status === 'NeedsReplan'),
    chosenId: search.call,
    chosen: chosen.call,
    isChosenGone: chosen.isGone,
    preview: previewOf(chosen.call, suggestion.data?.slot),
    choose: (callId: string) => void navigate({ search: (previous) => ({ ...previous, call: callId }) }),
    close: () => void navigate({ search: search.from === undefined ? {} : { from: search.from } }),
    move: (days: number) =>
      void navigate({ search: (previous) => ({ ...previous, from: toIso(board.period.from + days * DAY) }) }),
  };
}

export type BoardModel = ReturnType<typeof useBoardBehavior>;
