import { queryOptions, skipToken, useQuery, useQueryClient } from '@tanstack/react-query';
import { getRouteApi } from '@tanstack/react-router';
import { api } from '../api/client';
import { boardKey } from '../api/queries';
import { defaultStart, type Period, periodFrom } from '../harbour/period';
import { DAY, startOfDay } from '../shared/time';

const route = getRouteApi('/');

const toIso = (time: number) => new Date(time).toISOString();

const loadBoard = ({ from, to }: Period) => api.board(toIso(from), toIso(to));

export function boardOptions(period: Period | undefined) {
  return queryOptions({ queryKey: [...boardKey, period?.from], queryFn: period ? () => loadBoard(period) : skipToken });
}

/** The visible period: the one in the URL, or one that is chosen once from the calls that need a plan. */
export function usePeriod() {
  const client = useQueryClient();
  const navigate = route.useNavigate();
  const { from } = route.useSearch();
  const first = useQuery({
    queryKey: ['first-day'],
    queryFn: async () => {
      const now = Date.now();
      const today = await client.query(boardOptions(periodFrom(startOfDay(now))));
      return defaultStart(today.calls, now);
    },
    enabled: from === undefined,
    staleTime: Infinity,
    gcTime: Infinity,
  });
  const start = from === undefined ? first.data : Date.parse(from);
  const period: Period | undefined = start === undefined ? undefined : periodFrom(start);
  return {
    period,
    hasFailed: period === undefined && first.isError && !first.isFetching,
    onRetry: () => void first.refetch(),
    onMove: (days: number) => {
      if (period) {
        void navigate({ search: (search) => ({ ...search, from: toIso(period.from + days * DAY) }) });
      }
    },
  };
}
