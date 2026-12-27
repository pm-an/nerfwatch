import { skipToken, useQuery } from '@tanstack/react-query';
import { useState } from 'react';
import { callKey, getBoard, type Board, type Call } from '../api/harbour';
import { DAY } from '../shared/time';

/**
 * The call named in the URL. The board only holds planned calls of the period in view, so a call
 * outside it is looked up in the widest period around it.
 */
export function useSelectedCall(id: string | undefined, from: number, board: Board) {
  const inView = board.calls.find((call) => call.id === id);
  const lookup = useQuery({
    queryKey: callKey(id),
    queryFn:
      id === undefined || inView
        ? skipToken
        : async () => {
            const wide = await getBoard(from - 14 * DAY, from + 17 * DAY);
            return wide.calls.find((call) => call.id === id) ?? null;
          },
  });
  const current = inView ?? lookup.data ?? undefined;

  // The last state seen keeps the panel, and what was typed into it, while a lookup is under way.
  const [seen, setSeen] = useState<Call>();
  if (current && current !== seen) {
    setSeen(current);
  }

  return {
    call: current ?? (seen?.id === id ? seen : undefined),
    gone: inView === undefined && lookup.data === null,
  };
}
