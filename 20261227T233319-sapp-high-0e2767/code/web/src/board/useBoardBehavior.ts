import { keepPreviousData, skipToken, useQuery } from '@tanstack/react-query';
import { getRouteApi } from '@tanstack/react-router';
import { useRef } from 'react';
import { boardQuery, defaultStartQuery, needsPlan, suggestionQuery } from '../api/queries';
import type { BoardResponse, CallResponse, DayPlanResponse, SlotResponse } from '../api/schema';
import { buildChart } from '../chart/buildChart';
import { stayOf, type Stay } from '../chart/layout';
import { useDayPlanBehavior } from '../dayplan/useDayPlanBehavior';
import { addHours, periodHours, spanOf } from '../shared/time';

const stepHours = 24;
const route = getRouteApi('/');

export function useBoardBehavior() {
  const { search, choose, showFrom } = useAddress();
  const chartRef = useRef<HTMLElement>(null);
  const focusChart = () => {
    chartRef.current?.focus();
  };

  const { start, board, source } = useHarbour(search.from);
  const dayPlan = useDayPlanBehavior(focusChart);
  const suggestion = useQuery({
    ...suggestionQuery(search.call ?? ''),
    ...(search.call === undefined ? { queryFn: skipToken } : {}),
  });

  const move = (hours: number) => {
    if (start !== undefined) {
      showFrom(addHours(start, hours));
    }
  };

  return {
    chartRef,
    chosenId: search.call,
    isLoading: source.isPending || board.isPlaceholderData,
    hasFailed: source.isError,
    harbour:
      board.data && start !== undefined
        ? describeHarbour(board.data, start, search.call, suggestion.data?.slot ?? null, dayPlan.proposal)
        : null,
    dayPlan,
    retry: () => {
      void source.refetch();
    },
    showEarlier: () => {
      move(-stepHours);
    },
    showLater: () => {
      move(stepHours);
    },
    choose,
    closePlan: () => {
      choose(undefined);
      focusChart();
    },
  };
}

/** Loads the board, after asking the API where it starts when the address doesn't say. */
function useHarbour(from: string | undefined) {
  const defaultStart = useQuery({ ...defaultStartQuery, enabled: from === undefined });
  const start = from ?? defaultStart.data;
  const board = useQuery({
    ...boardQuery(start ?? ''),
    ...(start === undefined ? { queryFn: skipToken } : {}),
    placeholderData: keepPreviousData,
  });
  const source = start === undefined ? defaultStart : board;
  return { start, board, source };
}

/** The choices that a link to the board carries. */
function useAddress() {
  const search = route.useSearch();
  const navigate = route.useNavigate();
  return {
    search,
    choose: (call: string | undefined) => {
      void navigate({ search: (previous) => ({ ...previous, call }) });
    },
    showFrom: (from: string) => {
      void navigate({ search: (previous) => ({ ...previous, from }) });
    },
  };
}

function describeHarbour(
  board: BoardResponse,
  start: string,
  chosenId: string | undefined,
  slot: SlotResponse | null,
  proposal: DayPlanResponse | undefined,
) {
  const period = spanOf(start, periodHours);
  const chosen = board.calls.find((call) => call.id === chosenId);
  const proposed = proposal ? describeProposal(board.calls, proposal) : null;
  const suggested = chosen && slot ? [stayOf(chosen, slot.berth, slot.arrival, false)] : [];
  return {
    period,
    berths: board.berths,
    waiting: board.calls.filter((call) => call.status === 'Waiting'),
    toReplan: board.calls.filter((call) => call.status === 'NeedsReplan'),
    canPlanDay: board.calls.some(needsPlan),
    chosen,
    proposed,
    chart: buildChart(board, period, chosen, proposed?.stays ?? suggested, Date.now()),
  };
}

function describeProposal(calls: readonly CallResponse[], proposal: DayPlanResponse): { stays: Stay[]; leftOut: CallResponse[] } {
  const byId = new Map(calls.map((call) => [call.id, call]));
  return {
    stays: proposal.stays
      .flatMap((stay) => {
        const call = byId.get(stay.callId);
        return call ? [stayOf(call, stay.berth, stay.arrival, false)] : [];
      })
      .sort((first, second) => first.arrival - second.arrival),
    leftOut: proposal.leftOut.flatMap((id) => byId.get(id) ?? []),
  };
}
