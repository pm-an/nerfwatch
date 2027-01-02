import { useQuery, useQueryClient } from '@tanstack/react-query';
import { useNavigate, useSearch } from '@tanstack/react-router';
import { useMemo, useState } from 'react';
import { boardQuery, useSuggestion } from '../api/queries';
import type { BoardResponse, CallResponse, SlotResponse } from '../api/schema';
import { passableSpans, toMarks } from '../chart/tide';
import type { Stay } from '../chart/visits';
import { useDayPlanBehavior } from '../dayPlan/useDayPlanBehavior';
import { clampStart, day, formatDate, midnightBefore, periodEnd } from '../shared/time';

export type BoardBehavior = ReturnType<typeof useBoardBehavior>;

const isOpen = (call: CallResponse) => call.status === 'Waiting' || call.status === 'NeedsReplan';

const withStatus = (board: BoardResponse, status: CallResponse['status']) => board.calls.filter((call) => call.status === status);

const isAlreadyPlanned = (call: CallResponse, slot: SlotResponse) =>
  call.status === 'Planned' && call.plannedBerth === slot.berth && call.plannedArrival !== null && Date.parse(call.plannedArrival) === Date.parse(slot.arrival);

/** The midnight before the first requested arrival among the calls without a place. */
function openingStart(board: BoardResponse, today: number) {
  const requested = board.calls.filter(isOpen).map((call) => Date.parse(call.requestedArrival));
  return requested.length > 0 ? clampStart(midnightBefore(Math.min(...requested))) : today;
}

/** The start from the address, or else one that is chosen when the page opens and then stays. */
function usePeriodStart() {
  const { from } = useSearch({ from: '/' });
  const [today] = useState(() => midnightBefore(Date.now()));
  const opening = useQuery({
    ...boardQuery(today),
    queryKey: ['opening', today],
    enabled: from === undefined,
    staleTime: Infinity,
    refetchInterval: false,
  });
  return { opening, start: from ?? (opening.data && openingStart(opening.data, today)) };
}

export function useBoardBehavior() {
  const { call: chosenId } = useSearch({ from: '/' });
  const navigate = useNavigate({ from: '/' });
  const client = useQueryClient();
  const { opening, start } = usePeriodStart();
  const query = useQuery({ ...boardQuery(start ?? 0), enabled: start !== undefined });
  const active = start === undefined ? opening : query;
  const board = start === undefined ? undefined : query.data;

  const waiting = board ? withStatus(board, 'Waiting') : [];
  const replan = board ? withStatus(board, 'NeedsReplan') : [];
  const chosen = board?.calls.find((call) => call.id === chosenId);
  const period = useMemo(() => ({ from: start ?? 0, to: periodEnd(start ?? 0) }), [start]);
  const dayPlan = useDayPlanBehavior({
    loadBoard: () => client.query({ ...boardQuery(period.from), staleTime: 0 }),
    hasCalls: waiting.length + replan.length > 0,
  });

  const slot = useSuggestion(chosen?.id).data?.slot;
  const suggested = useMemo<Stay[]>(
    () => (chosen && slot && !isAlreadyPlanned(chosen, slot) ? [{ call: chosen, berth: slot.berth, arrival: Date.parse(slot.arrival), kind: 'suggested' }] : []),
    [chosen, slot],
  );

  const waterSpans = useMemo(
    () => (board && chosen ? passableSpans(toMarks(board.tides), board.rules, chosen.draught, period) : []),
    [board, chosen, period],
  );

  const move = (step: number) => () => {
    void navigate({ resetScroll: false, search: (previous) => ({ ...previous, from: clampStart(period.from + step) }) });
  };

  return {
    board,
    period,
    periodName: start === undefined ? undefined : { from: formatDate(period.from), to: formatDate(period.to - day), year: new Date(period.from).getUTCFullYear() },
    isLoading: active.isFetching && (!board || query.isPlaceholderData),
    isChartReady: board !== undefined && !query.isPlaceholderData,
    hasFailed: active.isError && !active.isFetching,
    waiting,
    replan,
    chosen,
    chosenId,
    waterSpans,
    previews: dayPlan.proposal ? dayPlan.previews : suggested,
    dayPlan,
    onEarlier: move(-day),
    onLater: move(day),
    onRetry: () => {
      void active.refetch();
    },
    onChoose: (callId: string) => {
      void navigate({ resetScroll: false, search: (previous) => ({ ...previous, call: callId }) });
    },
  };
}

