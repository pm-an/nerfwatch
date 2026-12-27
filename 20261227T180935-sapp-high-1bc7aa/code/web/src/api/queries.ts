import { keepPreviousData, queryOptions, type QueryClient } from '@tanstack/react-query';
import { defaultStart, periodFrom, type Period } from '../board/period';
import { minute, startOfDay } from '../shared/time';
import { api } from './client';

const harbour = 'harbour';

export function boardQuery(period: Period) {
  return queryOptions({
    queryKey: [harbour, 'board', period.from],
    queryFn: () => api.board(new Date(period.from).toISOString(), new Date(period.to).toISOString()),
    placeholderData: keepPreviousData,
    refetchInterval: minute,
  });
}

/** Asked once per visit of the page, so that the period does not move while the planner works. */
export function defaultStartQuery(client: QueryClient) {
  return queryOptions({
    queryKey: ['default-start'],
    queryFn: async () => {
      const today = startOfDay(Date.now());
      return defaultStart(await client.query(boardQuery(periodFrom(today))), today);
    },
    staleTime: Infinity,
    gcTime: Infinity,
  });
}

export function suggestionQuery(callId: string) {
  return queryOptions({ queryKey: [harbour, 'suggestion', callId], queryFn: () => api.suggestion(callId) });
}

/** Loads everything on the screen that depends on the harbour again. */
export function reloadHarbour(client: QueryClient) {
  return client.invalidateQueries({ queryKey: [harbour] });
}

/** Marks a request that saves a plan. Only one may run at a time. */
export const saveKey = ['save-plan'];
