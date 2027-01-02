import { keepPreviousData, useQuery, useQueryClient } from '@tanstack/react-query';
import { getRouteApi } from '@tanstack/react-router';
import { useEffect, useRef, useState } from 'react';
import type { Board, Call } from '../api/client';
import { boardQuery } from '../api/queries';
import { clampStart, DAY_MS, startOfDay, toIso } from '../shared/time';

const route = getRouteApi('/');

/** The midnight before the first ship that still needs a plan, or today's. */
function openingStart(board: Board, today: number) {
  const requested = board.calls
    .filter((call) => call.status === 'Waiting' || call.status === 'NeedsReplan')
    .map((call) => Date.parse(call.requestedArrival));
  return requested.length > 0 ? clampStart(startOfDay(Math.min(...requested))) : today;
}

/** The start of the period: from the URL, or chosen once and written there. */
function usePeriod() {
  const { from } = route.useSearch();
  const navigate = route.useNavigate();
  const [today] = useState(() => startOfDay(Date.now()));
  const start = from === undefined ? undefined : clampStart(Date.parse(from));
  const opening = useQuery({ ...boardQuery(start === undefined ? today : undefined), refetchInterval: false });
  const chosen = start === undefined && opening.data ? openingStart(opening.data, today) : undefined;
  useEffect(() => {
    if (chosen !== undefined) {
      void navigate({ search: (previous) => ({ ...previous, from: toIso(chosen) }), replace: true });
    }
  }, [chosen, navigate]);
  const moveTo = (time: number) => {
    void navigate({ search: (previous) => ({ ...previous, from: toIso(clampStart(time)) }), resetScroll: false });
  };
  return { start, opening, moveTo };
}

/** The chosen call as last seen: it stays open when a change moves it out of the board. */
function useSelection(board: Board | undefined) {
  const { from: start, call: id } = route.useSearch();
  const navigate = route.useNavigate();
  const opener = useRef<Element | null>(null);
  const [remembered, setRemembered] = useState<Call>();
  const [readFrom, setReadFrom] = useState<Board>();
  const found = board?.calls.find((call) => call.id === id);
  // Only a newly read board replaces what is remembered; a save in between knows better than the old one.
  if (board !== readFrom || (found && remembered?.id !== id)) {
    setReadFrom(board);
    if (found) {
      setRemembered(found);
    }
  }

  return {
    selected: found ?? (remembered && remembered.id === id ? remembered : undefined),
    remember: setRemembered,
    choose: (callId: string) => {
      opener.current = document.activeElement;
      void navigate({ search: (previous) => ({ ...previous, call: callId }), resetScroll: false });
    },
    close: () => {
      void navigate({ search: start === undefined ? {} : { from: start }, resetScroll: false });
      if (opener.current instanceof HTMLElement && opener.current.isConnected) {
        opener.current.focus();
      }
    },
  };
}

export function useBoardBehavior() {
  const client = useQueryClient();
  const { start, opening, moveTo } = usePeriod();
  const board = useQuery({ ...boardQuery(start), placeholderData: keepPreviousData });
  const selection = useSelection(board.data);
  const calls = board.data?.calls ?? [];
  const failed = board.isError || (start === undefined && opening.isError);

  return {
    ...selection,
    board: board.data,
    /** When the harbour was last read: the present, as far as the board knows it. */
    readAt: board.dataUpdatedAt,
    start,
    waiting: calls.filter((call) => call.status === 'Waiting'),
    replan: calls.filter((call) => call.status === 'NeedsReplan'),
    loading: !failed && board.data === undefined,
    failed,
    retry: () => { void (start === undefined ? opening.refetch() : board.refetch()); },
    /** The revision in the newest board that has been read. */
    latestRevision: (callId: string) =>
      client.getQueryData(boardQuery(start).queryKey)?.calls.find((call) => call.id === callId)?.revision,
    /** Reads the board again and gives what it says now. */
    reload: async () => {
      const result = await board.refetch({ throwOnError: true });
      if (!result.data) {
        throw new Error('The board has no data.');
      }
      return result.data;
    },
    earlier: () => { if (start !== undefined) { moveTo(start - DAY_MS); } },
    later: () => { if (start !== undefined) { moveTo(start + DAY_MS); } },
  };
}
