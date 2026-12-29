import { keepPreviousData, skipToken, useQuery } from '@tanstack/react-query';
import { getRouteApi } from '@tanstack/react-router';
import { boardQuery, openingDayQuery, suggestionQuery, VISIBLE_TIME } from '../api/queries';
import type { BoardResponse, CallResponse } from '../api/schema';
import type { ChartStay } from '../chart/layout';
import { useDayPlanBehavior, type DayPlanModel } from '../dayPlan/useDayPlanBehavior';
import { rulesAt } from '../tide/tide';
import { DAY, fromAddress, MINUTE } from '../time/time';

const route = getRouteApi('/');

function toStay(board: BoardResponse, call: CallResponse, berth: string, arrival: number, isProposed: boolean): ChartStay {
  return {
    callId: call.id,
    vesselName: call.vesselName,
    berth,
    arrival,
    departure: arrival + call.stayMinutes * MINUTE,
    transit: (rulesAt(board.rules, arrival)?.transitMinutes ?? 0) * MINUTE,
    isProposed,
  };
}

function plannedStays(board: BoardResponse): ChartStay[] {
  return board.calls.flatMap((call) =>
    call.status === 'Planned' && call.plannedBerth !== null && call.plannedArrival !== null
      ? [toStay(board, call, call.plannedBerth, Date.parse(call.plannedArrival), false)]
      : [],
  );
}

/** What the chart previews: the plan of the day when there is one, else the suggestion for the chosen call. */
function usePreview(board: BoardResponse | undefined, chosen: CallResponse | undefined, proposal: DayPlanModel['proposal']): ChartStay[] {
  const { data } = useQuery({ ...suggestionQuery(chosen?.id ?? ''), ...(chosen ? {} : { queryFn: skipToken }) });
  if (!board) {
    return [];
  }
  if (proposal) {
    return proposal.stays.flatMap(({ call, berth, arrival }) => (call ? [toStay(board, call, berth, arrival, true)] : []));
  }
  return chosen && data?.slot ? [toStay(board, chosen, data.slot.berth, Date.parse(data.slot.arrival), true)] : [];
}

export function useBoardBehavior() {
  const search = route.useSearch();
  const navigate = route.useNavigate();
  const addressed = fromAddress(search.from);
  const opening = useQuery({ ...openingDayQuery, enabled: addressed === null });
  const from = addressed ?? opening.data;
  const loading = useQuery({
    ...boardQuery(from ?? 0),
    ...(from === undefined ? { queryFn: skipToken } : {}),
    placeholderData: keepPreviousData,
  });
  const board = loading.data;
  const dayPlan = useDayPlanBehavior(from);
  const chosen = board?.calls.find((call) => call.id === search.call);
  const preview = usePreview(board, chosen, dayPlan.proposal);
  const waiting = board?.calls.filter((call) => call.status === 'Waiting') ?? [];
  const toReplan = board?.calls.filter((call) => call.status === 'NeedsReplan') ?? [];

  const show = (next: typeof search) => {
    void navigate({ search: next, resetScroll: false });
  };
  const moveBy = (time: number) => {
    if (from !== undefined) {
      show({ ...search, from: new Date(from + time).toISOString() });
    }
  };
  return {
    board,
    dayPlan,
    chosen,
    waiting,
    toReplan,
    period: from === undefined ? null : { from, to: from + VISIBLE_TIME },
    stays: board ? [...plannedStays(board), ...preview] : [],
    loadedAt: loading.dataUpdatedAt,
    isLoading: opening.isLoading || loading.isPending || loading.isPlaceholderData,
    hasFailed: opening.isError || loading.isError,
    isChoiceOutOfView: search.call !== undefined && board !== undefined && !chosen,
    canPlanDay: waiting.length + toReplan.length > 0 && !dayPlan.isPlanning,
    showEarlier: () => {
      moveBy(-DAY);
    },
    showLater: () => {
      moveBy(DAY);
    },
    choose: (call: string) => {
      show({ ...search, call });
    },
    close: () => {
      show(search.from === undefined ? {} : { from: search.from });
    },
    retry: () => {
      void (from === undefined ? opening.refetch() : loading.refetch());
    },
  };
}

export type BoardModel = ReturnType<typeof useBoardBehavior>;
