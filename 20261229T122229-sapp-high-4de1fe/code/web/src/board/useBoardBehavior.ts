import { keepPreviousData, useQuery } from '@tanstack/react-query';
import { useState } from 'react';
import type { Board, Call } from '../api/client';
import { boardQuery, suggestionQuery } from '../api/queries';
import { isInView, plannedStays } from '../chart/layout';
import { boardRoute } from '../router';
import { clampStart, DAY, parseTime, startOfDay, toIso } from '../shared/time';

const isOpen = (call: Call) => call.status === 'Waiting' || call.status === 'NeedsReplan';

/** The day of the earliest call that needs a place, or today. */
function defaultStart(calls: readonly Call[], today: number): number {
  const requested = calls.filter(isOpen).map((call) => parseTime(call.requestedArrival) ?? today);
  return clampStart(startOfDay(requested.reduce((first, time) => Math.min(first, time), requested[0] ?? today)));
}

function usePeriod() {
  const search = boardRoute.useSearch();
  const asked = parseTime(search.from);
  const [today] = useState(() => startOfDay(Date.now()));
  const [opened, setOpened] = useState<number>();
  const from = asked === undefined ? opened : clampStart(asked);
  const query = useQuery({
    ...boardQuery(from ?? today),
    // Moving the period keeps the old board on the screen until the new one is here.
    ...(asked !== undefined && opened !== undefined ? { placeholderData: keepPreviousData } : {}),
  });

  // The default is chosen once, so that it stays put while calls come and go.
  if (opened === undefined && query.data) {
    setOpened(from ?? defaultStart(query.data.calls, today));
  }
  return { from: from ?? today, board: from === undefined ? undefined : query.data, query };
}

/** The chosen call as the board has it, or as it was last seen when the board no longer lists it. */
function useChosenCall(callId: string | undefined, board: Board | undefined, from: number) {
  const [seen, setSeen] = useState<Call>();
  const listed = board?.calls.find((call) => call.id === callId);
  // A board still on its way from before a save must not replace what the save returned.
  if (listed && listed !== seen && (listed.id !== seen?.id || listed.revision >= seen.revision)) {
    setSeen(listed);
  }
  const call = listed ?? (seen?.id === callId ? seen : undefined);
  // A planned call outside the period is not listed, although nothing happened to it.
  const elsewhere = call && board && plannedStays([call]).some((stay) => !isInView(stay, board.rules, from));
  return { call, gone: call !== undefined && board !== undefined && !listed && !elsewhere, remember: setSeen };
}

function useSuggestedSlot(call: Call | undefined, gone: boolean) {
  const query = useQuery({ ...suggestionQuery(call?.id ?? '', call?.revision ?? 0), enabled: call !== undefined && !gone });
  return {
    slot: query.data?.slot,
    failed: query.isError,
    retry: () => {
      void query.refetch();
    },
  };
}

export function useBoardBehavior() {
  const navigate = boardRoute.useNavigate();
  const { call: callId } = boardRoute.useSearch();
  const { from, board, query } = usePeriod();
  const chosen = useChosenCall(callId, board, from);
  const suggestion = useSuggestedSlot(chosen.call, chosen.gone);

  const move = (by: number) => {
    void navigate({ search: (search) => ({ ...search, from: toIso(clampStart(from + by)) }) });
  };
  return {
    from,
    board,
    failed: query.isError,
    retry: () => {
      void query.refetch();
    },
    earlier: () => {
      move(-DAY);
    },
    later: () => {
      move(DAY);
    },
    callId,
    ...chosen,
    suggestion,
    // The period goes into the link with the call, so that the link opens the same view.
    choose: (id: string) => {
      void navigate({ search: { from: toIso(from), call: id } });
    },
    close: () => {
      document.querySelector<HTMLElement>(`[data-call="${CSS.escape(callId ?? '')}"]`)?.focus();
      void navigate({ search: { from: toIso(from) } });
    },
    waiting: board?.calls.filter((call) => call.status === 'Waiting') ?? [],
    replan: board?.calls.filter((call) => call.status === 'NeedsReplan') ?? [],
  };
}

export type BoardModel = ReturnType<typeof useBoardBehavior>;
