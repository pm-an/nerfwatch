import { queryOptions, skipToken, type QueryClient } from '@tanstack/react-query';
import { HOUR } from '../shared/time';
import { getBoard, getSuggestion, type Board, type Call } from './client';

export const PERIOD_HOURS = 48;

/** Shared by every save, so that one save blocks the start of another. */
export const SAVE_KEY = ['save'];

export type LoadedBoard = Board & { from: number };

export async function loadBoard(from: number, hours = PERIOD_HOURS): Promise<LoadedBoard> {
  return { ...(await getBoard(from, from + hours * HOUR)), from };
}

export function boardQuery(from: number, hours = PERIOD_HOURS) {
  return queryOptions({
    queryKey: ['board', from, hours],
    queryFn: () => loadBoard(from, hours),
    refetchInterval: 60_000,
  });
}

export function suggestionQuery(call: Call | undefined) {
  return queryOptions({
    queryKey: ['suggestion', call?.id, call?.revision],
    queryFn: call ? () => getSuggestion(call.id) : skipToken,
  });
}

export async function refreshHarbour(client: QueryClient): Promise<void> {
  await Promise.all([client.invalidateQueries({ queryKey: ['board'] }), client.invalidateQueries({ queryKey: ['suggestion'] })]);
}
