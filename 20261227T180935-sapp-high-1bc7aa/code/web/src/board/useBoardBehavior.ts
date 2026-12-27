import { useQuery, useQueryClient } from '@tanstack/react-query';
import { getRouteApi } from '@tanstack/react-router';
import { boardQuery, defaultStartQuery } from '../api/queries';
import { day } from '../shared/time';
import { periodFrom } from './period';

const route = getRouteApi('/');

/** The visible period, the chosen call and the harbour in that period. */
export function useBoardBehavior() {
  const client = useQueryClient();
  const search = route.useSearch();
  const navigate = route.useNavigate();
  const linkedStart = search.from === undefined ? undefined : Date.parse(search.from);
  const defaultStart = useQuery({ ...defaultStartQuery(client), enabled: linkedStart === undefined });
  const start = linkedStart ?? defaultStart.data;
  const period = start === undefined ? undefined : periodFrom(start);
  const board = useQuery({ ...boardQuery(period ?? periodFrom(0)), enabled: period !== undefined });

  const move = (distance: number) => {
    if (period) {
      void navigate({ search: (current) => ({ ...current, from: new Date(period.from + distance).toISOString() }) });
    }
  };
  const failed = start === undefined ? defaultStart.isError : board.isError;

  return {
    period,
    board: period && board.data,
    callId: search.call,
    failed,
    isLoading: !failed && (!period || !board.data || board.isPlaceholderData),
    retry: () => void (start === undefined ? defaultStart.refetch() : board.refetch()),
    showEarlier: () => {
      move(-day);
    },
    showLater: () => {
      move(day);
    },
    choose: (call: string | undefined) => {
      const { from } = search;
      void navigate({ search: { ...(from === undefined ? {} : { from }), ...(call === undefined ? {} : { call }) } });
    },
  };
}
