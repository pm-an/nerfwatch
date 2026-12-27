import { keepPreviousData, skipToken, useQuery } from '@tanstack/react-query';
import { useNavigate, useSearch } from '@tanstack/react-router';
import { boardQuery, getBoard } from '../api/harbour';
import { DAY, HOUR } from '../shared/time';
import { clampToCalendar, defaultFrom, parseFrom, PERIOD } from './period';

/** The period to open on when the URL names none. Chosen once and then kept. */
function useOpeningPeriod(needed: boolean) {
  return useQuery({
    queryKey: ['opening'],
    queryFn: needed
      ? async () => {
          const today = Math.floor(Date.now() / DAY) * DAY;
          const board = await getBoard(today, today + PERIOD);
          return defaultFrom(board.calls, Date.now());
        }
      : skipToken,
    staleTime: Infinity,
    gcTime: Infinity,
  });
}

export function useBoardBehavior() {
  const search = useSearch({ from: '/' });
  const navigate = useNavigate({ from: '/' });
  const chosen = parseFrom(search.from);
  const opening = useOpeningPeriod(chosen === undefined);
  const from = chosen ?? opening.data;
  const board = useQuery({
    ...boardQuery(from ?? 0),
    enabled: from !== undefined,
    placeholderData: keepPreviousData,
    refetchInterval: 30_000,
  });

  const periodFrom = (start: number) => new Date(start).toISOString();
  // The page stays where the planner is: a chosen call's panel may be far below the top on a small screen.
  const show = (next: { from?: string; call?: string }) => {
    void navigate({ search: next, resetScroll: false });
  };

  return {
    from,
    view: board.data,
    loadedAt: board.dataUpdatedAt,
    failed: board.isError || (chosen === undefined && opening.isError),
    selectedId: search.call,
    retry: () => {
      void (from === undefined ? opening.refetch() : board.refetch());
    },
    move: (hours: number) => {
      if (from !== undefined) {
        const next = Math.min(clampToCalendar(from + hours * HOUR), clampToCalendar(Infinity) - PERIOD);
        show({ ...search, from: periodFrom(next) });
      }
    },
    select: (call: string) => {
      // The period goes into the URL with the call, so that the link opens on what was chosen.
      show({ call, ...(from === undefined ? {} : { from: periodFrom(from) }) });
    },
    close: () => {
      show(from === undefined ? {} : { from: periodFrom(from) });
    },
  };
}
