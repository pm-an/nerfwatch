import { keepPreviousData, useQuery } from '@tanstack/react-query';
import { useNavigate, useSearch } from '@tanstack/react-router';
import { useRef } from 'react';
import { getBoard } from '../api/client';
import { boardKey, openingKey, refreshInterval } from '../api/queries';
import type { CallResponse } from '../api/schema';
import { DAY, startOfDay, type Period } from '../shared/time';
import type { BoardSearch } from './search';

const toPeriod = (from: number): Period => ({ from, to: from + 2 * DAY });

const readBoard = ({ from, to }: Period, signal: AbortSignal) => getBoard(new Date(from).toISOString(), new Date(to).toISOString(), signal);

const isOpen = (call: CallResponse) => call.status === 'Waiting' || call.status === 'NeedsReplan';

/** The first midnight at or before the earliest requested arrival of the open calls, or today. */
async function findOpeningDay(signal: AbortSignal): Promise<number> {
  const today = startOfDay(Date.now());
  const { calls } = await readBoard(toPeriod(today), signal);
  const requested = calls.filter(isOpen).map((call) => Date.parse(call.requestedArrival));
  return requested.length > 0 ? startOfDay(Math.min(...requested)) : today;
}

export function useBoardBehavior() {
  const search = useSearch({ from: '/' });
  const navigate = useNavigate({ from: '/' });
  const chartRef = useRef<HTMLElement>(null);
  const opening = useQuery({
    queryKey: openingKey,
    queryFn: ({ signal }) => findOpeningDay(signal),
    enabled: search.from === undefined,
    staleTime: Infinity,
    gcTime: Infinity,
  });
  const from = search.from === undefined ? opening.data : Date.parse(search.from);
  const period = from === undefined ? null : toPeriod(from);
  const key = boardKey(period ? new Date(period.from).toISOString() : '');
  const query = useQuery({
    queryKey: key,
    queryFn: ({ signal }) => readBoard(period ?? toPeriod(startOfDay(Date.now())), signal),
    enabled: period !== null,
    placeholderData: keepPreviousData,
    refetchInterval: refreshInterval,
  });

  const choose = (call: string | undefined) => {
    void navigate({ search: ({ from: start }: BoardSearch) => ({ ...(start ? { from: start } : {}), ...(call ? { call } : {}) }), resetScroll: false });
  };
  const move = (days: number) => {
    if (period) {
      void navigate({ search: (previous) => ({ ...previous, from: new Date(period.from + days * DAY).toISOString() }), resetScroll: false });
    }
  };

  const board = query.data ?? null;
  const calls = board?.calls ?? [];
  return {
    board,
    boardKey: key,
    period,
    chartRef,
    isFailed: opening.isError || query.isError,
    isLoadingPeriod: query.data === undefined || query.isPlaceholderData,
    waiting: calls.filter((call) => call.status === 'Waiting'),
    toReplan: calls.filter((call) => call.status === 'NeedsReplan'),
    selectedId: search.call,
    selected: calls.find((call) => call.id === search.call) ?? null,
    retry: () => {
      void (opening.isError ? opening.refetch() : query.refetch());
    },
    showEarlier: () => {
      move(-1);
    },
    showLater: () => {
      move(1);
    },
    choose,
    focusChart: () => chartRef.current?.focus(),
  };
}
