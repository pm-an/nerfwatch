import { keepPreviousData, queryOptions, useQuery } from '@tanstack/react-query';
import { getRouteApi } from '@tanstack/react-router';
import { boardQuery } from '../api/queries';
import { limitStart, openingStart, periodEnd, PERIOD_STEP } from '../time/period';
import { parseIso, toIso } from '../time/time';
import { useNow } from '../time/useNow';

const route = getRouteApi('/');

/** Asked once: the period stays where the page opened until the planner moves it. */
const openingQuery = queryOptions({
  queryKey: ['opening-period'],
  staleTime: Infinity,
  gcTime: Infinity,
  queryFn: async ({ client }) => {
    const now = Date.now();
    const board = await client.query(boardQuery(openingStart([], now)));
    return openingStart(board.calls, now);
  },
});

export function useBoardBehavior() {
  const search = route.useSearch();
  const navigate = route.useNavigate();
  const now = useNow();
  const chosenStart = search.from === undefined ? undefined : parseIso(search.from);
  const opening = useQuery({ ...openingQuery, enabled: chosenStart === undefined });
  const start = chosenStart ?? opening.data;
  const board = useQuery({ ...boardQuery(start ?? 0), enabled: start !== undefined, placeholderData: keepPreviousData });

  const hasFailed = board.isError || (start === undefined && opening.isError);
  const move = (step: number) => {
    if (start !== undefined) {
      void navigate({ search: (previous) => ({ ...previous, from: toIso(limitStart(start + step)) }) });
    }
  };

  return {
    now,
    board: board.data,
    period: start === undefined ? undefined : { start, end: periodEnd(start) },
    hasFailed,
    isLoading: !hasFailed && (start === undefined || board.isPending || board.isPlaceholderData),
    chosenId: search.call,
    chosenCall: board.data?.calls.find((call) => call.id === search.call),
    choose: (call: string) => {
      void navigate({ search: (previous) => ({ ...previous, call }) });
    },
    closeCall: () => {
      void navigate({ search: search.from === undefined ? {} : { from: search.from } });
    },
    moveEarlier: () => {
      move(-PERIOD_STEP);
    },
    moveLater: () => {
      move(PERIOD_STEP);
    },
    retry: () => {
      void (start === undefined ? opening.refetch() : board.refetch());
    },
  };
}

export type BoardBehavior = ReturnType<typeof useBoardBehavior>;
