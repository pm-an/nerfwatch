import { useIsMutating, useQuery, type QueryClient } from '@tanstack/react-query';
import { PERIOD, toIso } from '../time';
import { getBoard, getSuggestion } from './client';
import type { CallResponse } from './schema';

/** Shared by every mutation that saves a plan, so that only one runs at a time. */
export const SAVE_KEY = ['save'];

export const fetchPeriod = (from: number) => getBoard(toIso(from), toIso(from + PERIOD));

export const boardQuery = (from: number) => ({ queryKey: ['board', from], queryFn: () => fetchPeriod(from) });

export const useSuggestion = (call: CallResponse | undefined) =>
  useQuery({
    queryKey: ['suggestion', call?.id, call?.revision],
    queryFn: () => getSuggestion(call?.id ?? ''),
    enabled: call !== undefined,
  });

export async function refreshHarbour(client: QueryClient): Promise<void> {
  await Promise.all([
    client.invalidateQueries({ queryKey: ['board'] }),
    client.invalidateQueries({ queryKey: ['suggestion'] }),
  ]);
}

export function useSaving(): boolean {
  return useIsMutating({ mutationKey: SAVE_KEY }) > 0;
}

/** Asks the cache itself, which knows of a save before the buttons are drawn disabled. */
export const isSaving = (client: QueryClient) => client.isMutating({ mutationKey: SAVE_KEY }) > 0;
