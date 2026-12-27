import { queryOptions, type QueryClient } from '@tanstack/react-query';
import { api } from '../api/client';
import { toRequest, type Period } from './period';

const boardKey = 'board';
const suggestionKey = 'suggestion';

/** Every mutation that saves a plan carries this key, so that one save can keep all others waiting. */
export const saveKey = ['save'];

export function boardQuery(period: Period) {
  const { from, to } = toRequest(period);
  return queryOptions({ queryKey: [boardKey, from, to], queryFn: ({ signal }) => api.board(from, to, signal) });
}

/** What the board needs to choose its first period. It has a key of its own, so that it never passes for the board itself. */
export function openingQuery(today: Period) {
  const { from, to } = toRequest(today);
  return queryOptions({ queryKey: [boardKey, 'opening', from], queryFn: ({ signal }) => api.board(from, to, signal) });
}

export function suggestionQuery(callId: string) {
  return queryOptions({ queryKey: [suggestionKey, callId], queryFn: ({ signal }) => api.suggestion(callId, signal) });
}

/** Loads whatever is on the screen again after the harbour changed. */
export async function reloadHarbour(queries: QueryClient): Promise<void> {
  await Promise.all([queries.invalidateQueries({ queryKey: [boardKey] }), queries.invalidateQueries({ queryKey: [suggestionKey] })]);
}
