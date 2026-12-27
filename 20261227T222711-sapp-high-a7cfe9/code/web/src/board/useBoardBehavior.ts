import { keepPreviousData, skipToken, useQuery } from '@tanstack/react-query';
import { useNavigate, useSearch } from '@tanstack/react-router';
import { useState } from 'react';
import { getBoard, type Board, type Call } from '../api/client';
import { boardQuery, HOUR, PERIOD } from '../api/queries';

const DAY = 24 * HOUR;

/** The first midnight UTC at or before the earliest wish of a call that still needs a place. */
function openingStart(board: Board, today: number): number {
  const wishes = board.calls
    .filter((call) => call.status === 'Waiting' || call.status === 'NeedsReplan')
    .map((call) => Date.parse(call.requestedArrival));
  return Math.floor((wishes.length > 0 ? Math.min(...wishes) : today) / DAY) * DAY;
}

/** The start in the URL, or else the one chosen when the page opened. */
function usePeriodStart(inUrl: string | undefined) {
  const chosen = inUrl === undefined ? Number.NaN : Date.parse(inUrl);
  const opening = useQuery({
    queryKey: ['opening'],
    queryFn: Number.isNaN(chosen)
      ? async () => {
          const today = Math.floor(Date.now() / DAY) * DAY;
          return openingStart(await getBoard(today, today + PERIOD), today);
        }
      : skipToken,
    staleTime: Infinity,
    gcTime: Infinity,
  });
  return {
    from: Number.isNaN(chosen) ? opening.data : chosen,
    failed: Number.isNaN(chosen) && opening.isError,
    retry: opening.refetch,
  };
}

/** The chosen call, also when its stay is outside the period that is shown. */
function useChosenCall(callId: string | undefined, board: Board | undefined, from: number | undefined): Call | undefined {
  const shown = board?.calls.find((call) => call.id === callId);
  const missing = callId !== undefined && board !== undefined && !shown;
  const around = useQuery({
    queryKey: ['board', 'around', from],
    // The longest period the API gives.
    queryFn: missing && from !== undefined ? () => getBoard(from - 7 * DAY, from + 24 * DAY) : skipToken,
  });
  const found = shown ?? around.data?.calls.find((call) => call.id === callId);
  const [seen, setSeen] = useState<Call>();
  if (found && found !== seen) {
    setSeen(found);
  }
  // Kept while the board loads again, so that the panel stays with what the planner entered.
  return found ?? (seen && seen.id === callId ? seen : undefined);
}

export function useBoardBehavior() {
  const search = useSearch({ from: '/' });
  const navigate = useNavigate({ from: '/' });
  const start = usePeriodStart(search.from);
  const { from } = start;
  const board = useQuery({ ...boardQuery(from ?? 0), enabled: from !== undefined, placeholderData: keepPreviousData });
  const selected = useChosenCall(search.call, board.data, from);

  function show(at: number, call: string | undefined) {
    void navigate({ search: { from: new Date(at).toISOString(), ...(call === undefined ? {} : { call }) } });
  }

  return {
    from,
    board: board.data,
    selected,
    failed: board.isError || start.failed,
    retry: () => {
      void (from === undefined ? start.retry() : board.refetch());
    },
    move: (hours: number) => {
      if (from !== undefined) {
        show(from + hours * HOUR, search.call);
      }
    },
    select: (callId: string | undefined) => {
      if (from !== undefined) {
        show(from, callId);
      }
    },
  };
}
