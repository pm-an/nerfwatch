import { queryOptions, useQueryClient, type QueryClient } from '@tanstack/react-query';
import type { BoardResponse, CallResponse } from '../api/schema';
import { harbourApi } from '../api/harbourApi';
import { DAY, midnightBefore } from '../time/time';

export const PERIOD = 2 * DAY;

/** The longest period that the API gives in one answer. */
const WIDEST_PERIOD = 31 * DAY;

/** The planner keeps the board open all day while others plan too. */
const REFRESH_INTERVAL = 60_000;

const HARBOUR = 'harbour';

export const SAVING = ['save'];

export const savingCall = (callId: string) => [...SAVING, callId];

function fetchBoard(from: number, length: number): Promise<BoardResponse> {
  return harbourApi.board(new Date(from).toISOString(), new Date(from + length).toISOString());
}

export function isOpen(call: CallResponse): boolean {
  return call.status === 'Waiting' || call.status === 'NeedsReplan';
}

export const boardQuery = (from: number) =>
  queryOptions({
    queryKey: [HARBOUR, 'board', from],
    queryFn: () => fetchBoard(from, PERIOD),
    refetchInterval: REFRESH_INTERVAL,
  });

/** The board around a period, for a call that is planned before or after it. */
export const surroundingsQuery = (from: number) =>
  queryOptions({
    queryKey: [HARBOUR, 'surroundings', from],
    queryFn: () => fetchBoard(from - WIDEST_PERIOD / 2, WIDEST_PERIOD),
  });

export const suggestionQuery = (callId: string) =>
  queryOptions({
    queryKey: [HARBOUR, 'suggestion', callId],
    queryFn: () => harbourApi.suggestion(callId),
    refetchInterval: REFRESH_INTERVAL,
  });

/** Where the board opens. It is asked once, so that the board does not move when the first call gets a plan. */
export const openingQuery = queryOptions({
  queryKey: ['opening'],
  queryFn: async () => {
    const today = midnightBefore(Date.now());
    const { calls } = await fetchBoard(today, PERIOD);
    const requested = calls.filter(isOpen).map((call) => Date.parse(call.requestedArrival));
    return requested.length > 0 ? midnightBefore(Math.min(...requested)) : today;
  },
  staleTime: Infinity,
  gcTime: Infinity,
});

/** Loads everything on the screen that a change to the harbour may have touched. */
export function reloadHarbour(client: QueryClient): Promise<void> {
  return client.invalidateQueries({ queryKey: [HARBOUR] });
}

/** Runs a save, unless another one is still on its way. */
export function useSingleSave(): (save: () => void) => void {
  const client = useQueryClient();
  return (save) => {
    if (client.isMutating({ mutationKey: SAVING }) === 0) {
      save();
    }
  };
}
