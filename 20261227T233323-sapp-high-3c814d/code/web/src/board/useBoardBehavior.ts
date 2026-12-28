import { keepPreviousData, useQuery } from '@tanstack/react-query';
import { getRouteApi } from '@tanstack/react-router';
import { useState } from 'react';
import { boardQuery, suggestionQuery } from '../api/queries';
import type { BoardResponse, CallResponse } from '../api/schema';
import { DAY, clampStart, parseIso, startOfDay, toIso } from '../harbour/time';

const route = getRouteApi('/');

const isOpen = (call: CallResponse) => call.status === 'Waiting' || call.status === 'NeedsReplan';

function defaultStart(calls: readonly CallResponse[], today: number): number {
  const requested = calls.filter(isOpen).map((call) => Date.parse(call.requestedArrival));
  return requested.length === 0 ? today : startOfDay(Math.min(...requested));
}

/** The start of the period: from the URL, or else chosen once from the calls that are open when the page opens. */
function usePeriodStart() {
  const wanted = parseIso(route.useSearch().from);
  const [today] = useState(() => startOfDay(Date.now()));
  const [chosen, setChosen] = useState<number>();
  const probe = useQuery({ ...boardQuery(today), enabled: wanted === undefined && chosen === undefined });
  if (wanted === undefined && chosen === undefined && probe.data) {
    setChosen(defaultStart(probe.data.calls, today));
  }

  return { start: wanted ?? chosen, probe };
}

/**
 * The newest state seen of the chosen call. A planned call outside the period is not on the board,
 * so it is looked for in the longest period around it.
 */
function useChosenCall(id: string | undefined, board: BoardResponse | undefined, start: number | undefined) {
  const [remembered, setRemembered] = useState<CallResponse>();
  const inView = board?.calls.find((call) => call.id === id);
  const around = useQuery({
    ...boardQuery((start ?? 0) - 15 * DAY, 31 * DAY),
    enabled: id !== undefined && start !== undefined && board !== undefined && !inView,
  });
  const newest = [inView, around.data?.calls.find((call) => call.id === id), remembered]
    .filter((call): call is CallResponse => call !== undefined && call.id === id)
    .sort((a, b) => b.revision - a.revision)[0];
  if (newest && newest !== remembered) {
    setRemembered(newest);
  }

  return { chosen: newest, remember: setRemembered };
}

export function useBoardBehavior() {
  const navigate = route.useNavigate();
  const chosenId = route.useSearch().call;
  const { start, probe } = usePeriodStart();
  const board = useQuery({ ...boardQuery(start ?? 0), enabled: start !== undefined, placeholderData: keepPreviousData });
  const query = start === undefined ? probe : board;
  const data = start === undefined ? undefined : board.data;
  const { chosen, remember } = useChosenCall(chosenId, data, start);

  const suggestion = useQuery({ ...suggestionQuery(chosen?.id ?? '', chosen?.revision ?? 0), enabled: chosen !== undefined });
  const slot = suggestion.data?.slot;

  const move = (by: number) => {
    if (start !== undefined) {
      void navigate({ search: (search) => ({ ...search, from: toIso(clampStart(start + by)) }), resetScroll: false });
    }
  };

  return {
    period: start === undefined ? undefined : { from: start, to: start + 2 * DAY },
    board: data,
    /** When the board was last fetched: the planner's "now", as far as the data goes. */
    loadedAt: board.dataUpdatedAt,
    failed: query.isError && !data,
    retry: () => {
      void query.refetch();
    },
    waiting: data?.calls.filter((call) => call.status === 'Waiting') ?? [],
    replan: data?.calls.filter((call) => call.status === 'NeedsReplan') ?? [],
    chosen,
    suggested: chosen && slot ? { call: chosen, slot } : undefined,
    remember,
    choose: (call: string) => {
      void navigate({ search: (search) => ({ ...search, call }), resetScroll: false });
    },
    earlier: () => {
      move(-DAY);
    },
    later: () => {
      move(DAY);
    },
  };
}
