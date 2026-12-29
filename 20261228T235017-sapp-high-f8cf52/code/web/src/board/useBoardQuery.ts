import { keepPreviousData, skipToken, useQuery } from '@tanstack/react-query';
import { getBoard, type Call } from '../api/client';
import { boardKey } from '../api/queries';
import { clampStart, midnightBefore, PERIOD, toIso } from '../time';

const fetchBoard = (from: number, signal: AbortSignal) => getBoard(toIso(from), toIso(from + PERIOD), signal);

const toPlan = (call: Call) => call.status === 'Waiting' || call.status === 'NeedsReplan';

/** The midnight before the first ship still to plan asks to come, or today when there is none. */
async function defaultStart(signal: AbortSignal) {
  const today = midnightBefore(Date.now());
  const board = await fetchBoard(today, signal);
  const requested = board.calls.filter(toPlan).map((call) => Date.parse(call.requestedArrival));
  return requested.length === 0 ? today : clampStart(midnightBefore(Math.min(...requested)));
}

/** The board of the chosen period, or of the default one when the address names none. */
export function useBoardQuery(chosen: number | undefined) {
  // Chosen once, when the page opens: later changes to the calls must not move the board.
  const fallback = useQuery({
    queryKey: ['default-start'],
    queryFn: ({ signal }) => defaultStart(signal),
    enabled: chosen === undefined,
    staleTime: Infinity,
    gcTime: Infinity,
  });
  const from = chosen ?? fallback.data;
  const query = useQuery({
    queryKey: [...boardKey, from],
    queryFn: from === undefined ? skipToken : async ({ signal }) => ({ from, board: await fetchBoard(from, signal) }),
    placeholderData: keepPreviousData,
  });

  return {
    requested: from,
    shown: query.data,
    failed: query.isError || (chosen === undefined && fallback.isError),
    retry: () => {
      void (from === undefined ? fallback.refetch() : query.refetch());
    },
  };
}
