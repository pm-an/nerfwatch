import { keepPreviousData, useQuery, useQueryClient } from '@tanstack/react-query';
import { getRouteApi } from '@tanstack/react-router';
import { useState } from 'react';
import { boardQuery, firstPeriodQuery, periodLength, suggestionQuery } from '../api/queries';
import type { CallResponse } from '../api/schema';
import { buildChart, type Placement } from '../chart/chartModel';
import { useDayPlanBehavior } from '../dayPlan/useDayPlanBehavior';
import { day, formatTime, toIso } from '../shared/time';

const route = getRouteApi('/');

function useBoardData() {
  const client = useQueryClient();
  const { from: asked } = route.useSearch();
  const first = useQuery({ ...firstPeriodQuery(client), enabled: asked === undefined });
  const from = asked === undefined ? first.data : Date.parse(asked);
  const board = useQuery({ ...boardQuery(from ?? 0), enabled: from !== undefined, placeholderData: keepPreviousData });
  const current = from === undefined ? first : board;
  return {
    from,
    board: from === undefined ? undefined : board.data,
    isLoading: current.isFetching && (from === undefined || board.data === undefined || board.isPlaceholderData),
    isFailed: current.isError && !current.isFetching,
    onRetry: () => {
      void current.refetch();
    },
  };
}

/** The chosen call. It stays known when it is no longer on the board, so that the planner does not lose what they entered. */
function useChosenCall(calls: CallResponse[], callId: string | undefined) {
  const [lastSeen, setLastSeen] = useState<CallResponse>();
  const onBoard = calls.find((call) => call.id === callId);
  if (onBoard && onBoard !== lastSeen) {
    setLastSeen(onBoard);
  }

  return { call: onBoard ?? (lastSeen?.id === callId ? lastSeen : undefined), isOnBoard: onBoard !== undefined };
}

function useSuggestedPlacement(call: CallResponse | undefined): Placement[] {
  const suggestion = useQuery({ ...suggestionQuery(call?.id ?? ''), enabled: call !== undefined });
  const slot = suggestion.data?.slot;
  return call && slot ? [{ call, berth: slot.berth, arrival: Date.parse(slot.arrival), kind: 'preview' }] : [];
}

export function useBoardBehavior() {
  const { from, board, isLoading, isFailed, onRetry } = useBoardData();
  const search = route.useSearch();
  const navigate = route.useNavigate();
  const [openedAt] = useState(() => Date.now());
  const calls = board?.calls ?? [];
  const chosen = useChosenCall(calls, search.call);
  const suggested = useSuggestedPlacement(chosen.call);
  const dayPlan = useDayPlanBehavior(calls);

  const period = from === undefined ? undefined : { from, to: from + periodLength };
  const chart = board && period
    ? buildChart({ board, period, now: openedAt, selected: chosen.call, previews: [...suggested, ...dayPlan.placements] })
    : undefined;
  const move = (by: number) => {
    if (from !== undefined) {
      void navigate({ search: (current) => ({ ...current, from: toIso(from + by) }) });
    }
  };

  return {
    period: period && { from: formatTime(period.from), to: formatTime(period.to) },
    isLoading,
    isFailed,
    onRetry,
    onEarlier: () => {
      move(-day);
    },
    onLater: () => {
      move(day);
    },
    chart,
    waiting: calls.filter((call) => call.status === 'Waiting'),
    toReplan: calls.filter((call) => call.status === 'NeedsReplan'),
    selectedId: chosen.call?.id,
    onChoose: (id: string) => {
      void navigate({ search: (current) => ({ ...current, call: id }) });
    },
    plan: chosen.call && chart
      ? {
          call: chosen.call,
          isOnBoard: chosen.isOnBoard,
          berthCodes: chart.rows.map((row) => row.berth.code),
          windows: chart.windowTexts,
          onClose: () => {
            void navigate({ search: search.from === undefined ? {} : { from: search.from } });
          },
        }
      : undefined,
    dayPlan,
  };
}
