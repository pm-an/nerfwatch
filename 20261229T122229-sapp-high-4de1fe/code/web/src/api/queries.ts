import { queryOptions, useIsMutating, type QueryClient } from '@tanstack/react-query';
import { PERIOD, toIso } from '../shared/time';
import { api } from './client';

const REFRESH_EVERY = 60_000;

export const boardQuery = (from: number) =>
  queryOptions({
    queryKey: ['board', from],
    queryFn: ({ signal }) => api.board(toIso(from), toIso(from + PERIOD), signal),
    refetchInterval: REFRESH_EVERY,
  });

export const suggestionQuery = (callId: string, revision: number) =>
  queryOptions({
    queryKey: ['suggestion', callId, revision],
    queryFn: ({ signal }) => api.suggestion(callId, signal),
  });

/** Every mutation that saves a plan carries this key, so no two saves run beside each other. */
export const saveKey = ['save'];

export function useIsSaving(): boolean {
  return useIsMutating({ mutationKey: saveKey }) > 0;
}

export async function reloadHarbour(client: QueryClient): Promise<void> {
  await Promise.all([
    client.invalidateQueries({ queryKey: ['board'] }),
    client.invalidateQueries({ queryKey: ['suggestion'] }),
  ]);
}
