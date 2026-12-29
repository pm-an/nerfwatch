import { getRouteApi } from '@tanstack/react-router';
import { useState } from 'react';
import type { Call } from '../api/client';
import { clampStart, HOUR, toIso } from '../time';
import { useBoardQuery } from './useBoardQuery';

const route = getRouteApi('/');

function startIn(text: string | undefined) {
  const time = text === undefined ? Number.NaN : Date.parse(text);
  return Number.isNaN(time) ? undefined : clampStart(time);
}

/** A call planned outside the period leaves the board but stays open in its panel. */
function useChosenCall(calls: readonly Call[] | undefined, id: string | undefined) {
  const found = calls?.find((call) => call.id === id);
  const [known, setKnown] = useState<Call>();
  if (found && found !== known) {
    setKnown(found);
  }
  return found ?? (known && known.id === id ? known : undefined);
}

function useAddress() {
  const search = route.useSearch();
  const navigate = route.useNavigate();
  const go = (next: { from?: number | undefined; call?: string | undefined }) => {
    void navigate({
      search: {
        ...(next.from === undefined ? {} : { from: toIso(next.from) }),
        ...(next.call === undefined ? {} : { call: next.call }),
      },
    });
  };
  return { search, go };
}

export function useBoardBehavior() {
  const { search, go } = useAddress();
  const { requested, shown, failed, retry } = useBoardQuery(startIn(search.from));
  const board = shown?.board;
  const selected = useChosenCall(board?.calls, search.call);

  return {
    from: shown?.from,
    board,
    selected,
    waiting: board?.calls.filter((call) => call.status === 'Waiting') ?? [],
    replan: board?.calls.filter((call) => call.status === 'NeedsReplan') ?? [],
    failed,
    retry,
    move: (hours: number) => {
      if (requested !== undefined) {
        go({ from: clampStart(requested + hours * HOUR), call: search.call });
      }
    },
    // The period goes into the address too, so that the link opens the same board.
    select: (call: string) => {
      go({ from: requested, call });
    },
    close: () => {
      go({ from: requested });
      document.querySelector<HTMLElement>(`#call-${search.call ?? ''}, #stay-${search.call ?? ''}`)?.focus();
    },
  };
}

export type BoardBehavior = ReturnType<typeof useBoardBehavior>;
