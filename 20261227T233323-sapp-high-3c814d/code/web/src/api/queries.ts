import { queryOptions, type QueryClient } from '@tanstack/react-query';
import { DAY, toIso } from '../harbour/time';
import { api } from './client';

/** Every mutation that saves a plan carries this key, so that only one runs at a time. */
export const saveKey = ['save'] as const;

export function boardQuery(from: number, length = 2 * DAY) {
  return queryOptions({
    queryKey: ['board', from, length],
    queryFn: ({ signal }) => api.board(toIso(from), toIso(from + length), signal),
  });
}

export function suggestionQuery(id: string, revision: number) {
  return queryOptions({
    queryKey: ['suggestion', id, revision],
    queryFn: ({ signal }) => api.suggestion(id, signal),
  });
}

export async function reloadHarbour(client: QueryClient): Promise<void> {
  await Promise.all([client.invalidateQueries({ queryKey: ['board'] }), client.invalidateQueries({ queryKey: ['suggestion'] })]);
}
