import { queryOptions, type QueryClient } from '@tanstack/react-query';
import { PERIOD, toIso } from '../time';
import { api } from './client';

/** Shared by every mutation that saves a plan, so that no two run at once. */
export const saveKey = ['save'];

export const loadBoard = (from: number) => api.board(toIso(from), toIso(from + PERIOD));

export const boardQuery = (from: number) => queryOptions({ queryKey: ['board', from], queryFn: () => loadBoard(from) });

export const suggestionQuery = (callId: string) =>
  queryOptions({ queryKey: ['suggestion', callId], queryFn: () => api.suggestion(callId) });

/** A saved plan can change the board and every suggestion. */
export async function reloadHarbour(client: QueryClient): Promise<void> {
  await Promise.all([client.invalidateQueries({ queryKey: ['board'] }), client.invalidateQueries({ queryKey: ['suggestion'] })]);
}
