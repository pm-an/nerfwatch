import { keepPreviousData, useQuery } from '@tanstack/react-query';
import { getRouteApi } from '@tanstack/react-router';
import { useState } from 'react';
import type { CallResponse } from '../api/schema';
import { buildChart, plannedStays, type ChartStay } from '../chart/chartModel';
import { useDayPlanBehavior } from '../dayPlan/useDayPlanBehavior';
import { toIso } from '../time/time';
import { boardQuery, openingQuery, suggestionQuery } from './boardQueries';
import { defaultFrom, midnightBefore, movePeriod, periodFrom, type Period } from './period';

const route = getRouteApi('/');

function withStatus(calls: readonly CallResponse[] | undefined, status: CallResponse['status']): CallResponse[] {
  return calls?.filter((call) => call.status === status) ?? [];
}

export function useBoardBehavior() {
  const search = route.useSearch();
  const navigate = route.useNavigate();
  const period = usePeriod(search.from);
  const query = useQuery({ ...boardQuery(period.shown), placeholderData: keepPreviousData, enabled: period.isKnown });
  const board = query.data;
  const dayPlan = useDayPlanBehavior({ board, reloadBoard: () => query.refetch({ throwOnError: true }) });
  const chosen = board?.calls.find((call) => call.id === search.call);
  const suggested = useSuggestedStay(chosen);
  const preview = dayPlan.hasProposal ? dayPlan.chartStays : suggested;

  const move = (days: number) => {
    void navigate({ search: { ...search, from: toIso(movePeriod(period.shown, days).from) }, resetScroll: false });
  };

  return {
    board,
    period: period.shown,
    chart: board && buildChart(board, period.shown, [...plannedStays(board.calls), ...preview], chosen),
    waiting: withStatus(board?.calls, 'Waiting'),
    replan: withStatus(board?.calls, 'NeedsReplan'),
    chosenId: search.call,
    dayPlan,
    isLoading: period.isLoading || query.isPlaceholderData || (query.isFetching && !board),
    isFailed: period.isFailed || query.isError,
    retry: () => {
      period.retry();
      if (period.isKnown) {
        void query.refetch();
      }
    },
    moveEarlier: () => {
      move(-1);
    },
    moveLater: () => {
      move(1);
    },
    choose: (call: string) => {
      void navigate({ search: { ...search, call }, resetScroll: false });
    },
    close: () => {
      void navigate({ search: search.from === undefined ? {} : { from: search.from }, resetScroll: false });
    },
  };
}

/** The period in the URL, or else the one that fits the open calls at the moment the page opened. */
function usePeriod(from: string | undefined) {
  const [now] = useState(Date.now);
  const [openedAt, setOpenedAt] = useState<number>();
  const isKnown = from !== undefined || openedAt !== undefined;
  const today = periodFrom(midnightBefore(now));
  const first = useQuery({ ...openingQuery(today), enabled: !isKnown });
  if (!isKnown && first.data) {
    const open = [...withStatus(first.data.calls, 'Waiting'), ...withStatus(first.data.calls, 'NeedsReplan')];
    setOpenedAt(defaultFrom(open, now));
  }
  const shown: Period = from === undefined ? periodFrom(openedAt ?? today.from) : periodFrom(Date.parse(from));
  return {
    shown,
    isKnown,
    isLoading: !isKnown && first.isFetching,
    isFailed: !isKnown && first.isError,
    retry: () => {
      if (!isKnown) {
        void first.refetch();
      }
    },
  };
}

function useSuggestedStay(call: CallResponse | undefined): ChartStay[] {
  const { data } = useQuery({ ...suggestionQuery(call?.id ?? ''), enabled: call !== undefined });
  return call && data?.slot ? [{ call, berth: data.slot.berth, arrival: Date.parse(data.slot.arrival), isProposed: true }] : [];
}
