import { useQuery } from '@tanstack/react-query';
import { getRouteApi } from '@tanstack/react-router';
import { useState } from 'react';
import { api } from '../api/client';
import { boardQuery, suggestionQuery } from '../api/queries';
import type { BoardResponse, CallResponse } from '../api/schema';
import type { ChartStay } from '../chart/layout';
import { transitAt } from '../chart/tide';
import { useDayPlanBehavior } from '../day-plan/useDayPlanBehavior';
import { clampStart, day, parseStart, periodEnd, startOfDay, toIso } from '../shared/time';

const route = getRouteApi('/');

const needsPlan = ({ status }: CallResponse) => status === 'Waiting' || status === 'NeedsReplan';

async function findDefaultStart(signal: AbortSignal): Promise<number> {
  const today = startOfDay(Date.now());
  const { calls } = await api.board(toIso(today), toIso(periodEnd(today)), signal);
  const wanted = calls.filter(needsPlan).map((call) => Date.parse(call.requestedArrival));
  return wanted.length > 0 ? clampStart(startOfDay(Math.min(...wanted))) : today;
}

/** The start of the period: from the link, or else a default that is chosen once and then stays. */
function useStart() {
  const { from: linked } = route.useSearch();
  const start = parseStart(linked);
  const chosen = useQuery({
    queryKey: ['default-start'],
    queryFn: ({ signal }) => findDefaultStart(signal),
    enabled: start === undefined,
    staleTime: Infinity,
    gcTime: Infinity,
  });
  return { from: start ?? chosen.data, chosen };
}

function usePreview(call: CallResponse | undefined, board: BoardResponse | undefined): ChartStay[] {
  const { data } = useQuery({ ...suggestionQuery(call?.id ?? ''), enabled: call !== undefined });
  const slot = data?.slot;
  if (!call || !board || !slot || (slot.berth === call.plannedBerth && slot.arrival === call.plannedArrival && call.status === 'Planned')) {
    return [];
  }
  const arrival = Date.parse(slot.arrival);
  return [
    {
      key: `suggested-${call.id}`,
      callId: call.id,
      vessel: call.vesselName,
      berth: slot.berth,
      arrival,
      stayMinutes: call.stayMinutes,
      transit: transitAt(board.rules, arrival),
      isProposed: true,
    },
  ];
}

/** The chosen call lives in the link. A call saved outside the visible period is remembered, because the board no longer has it. */
function useChosenCall(board: BoardResponse | undefined) {
  const { call: chosenId, from } = route.useSearch();
  const navigate = route.useNavigate();
  const [saved, remember] = useState<CallResponse>();
  const [isChosenHere, setIsChosenHere] = useState(false);
  const onBoard = board?.calls.find((call) => call.id === chosenId);
  return {
    chosenId,
    chosen: onBoard ?? (saved?.id === chosenId ? saved : undefined),
    isChosenHere,
    remember,
    choose: (id: string) => {
      setIsChosenHere(true);
      void navigate({ search: (last) => ({ ...last, call: id }) });
    },
    close: () => {
      void navigate({ search: from === undefined ? {} : { from } });
    },
  };
}

export function useBoardBehavior() {
  const { from, chosen: defaultStart } = useStart();
  const board = useQuery({ ...boardQuery(from ?? 0), enabled: from !== undefined });
  const navigate = route.useNavigate();
  const call = useChosenCall(board.data);
  const preview = usePreview(call.chosen, board.data);

  const waiting = board.data?.calls.filter(({ status }) => status === 'Waiting') ?? [];
  const toReplan = board.data?.calls.filter(({ status }) => status === 'NeedsReplan') ?? [];
  const dayPlan = useDayPlanBehavior(from, waiting.length + toReplan.length > 0);

  const failedQuery = defaultStart.isError ? defaultStart : board;
  const isFailed = failedQuery.isError;
  const move = (days: number) => {
    if (from !== undefined) {
      void navigate({ search: (last) => ({ ...last, from: toIso(clampStart(from + days * day)) }) });
    }
  };
  return {
    from,
    board: board.data,
    isLoading: !isFailed && (board.data === undefined || board.isPlaceholderData),
    isFailed,
    retry: () => void failedQuery.refetch(),
    showEarlier: () => {
      move(-1);
    },
    showLater: () => {
      move(1);
    },
    waiting,
    toReplan,
    call,
    dayPlan,
    proposed: [...(dayPlan.proposal?.stays ?? []), ...(dayPlan.proposal ? [] : preview)],
  };
}

export type BoardViewProps = ReturnType<typeof useBoardBehavior>;
