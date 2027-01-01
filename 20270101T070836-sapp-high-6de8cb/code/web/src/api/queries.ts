import { queryOptions, useIsMutating, useQuery, type QueryClient } from '@tanstack/react-query';
import { toIso } from '../shared/time';
import { getBoard, getSuggestion, type Call } from './client';

const boardKey = 'board';
const suggestionKey = 'suggestion';
const refreshEvery = 60_000;

/** Every save carries this key, so that no two can run at once. */
export const saveKey = ['save'];

export const boardQuery = (from: number, to: number) =>
  queryOptions({
    queryKey: [boardKey, from, to],
    queryFn: () => getBoard(toIso(from), toIso(to)),
    refetchInterval: refreshEvery,
  });

export const useSuggestion = (call: Call | undefined) =>
  useQuery({
    queryKey: [suggestionKey, call?.id, call?.revision],
    queryFn: () => getSuggestion(call?.id ?? ''),
    enabled: call !== undefined,
  });

export const useIsSaving = (): boolean => useIsMutating({ mutationKey: saveKey }) > 0;

export async function reloadHarbour(client: QueryClient): Promise<void> {
  await Promise.all([
    client.invalidateQueries({ queryKey: [boardKey] }),
    client.invalidateQueries({ queryKey: [suggestionKey] }),
  ]);
}
