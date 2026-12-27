import { keepPreviousData, useQuery } from '@tanstack/react-query';
import { useNavigate, useSearch } from '@tanstack/react-router';
import { useCallback, useEffect, useState } from 'react';
import type { Call } from '../api/client';
import { boardQuery } from '../api/queries';
import { day, midnight, parseStart, periodFrom } from '../time';

// The board stays open all day, so it looks for changes by others on its own.
const refreshEvery = 60_000;

const needsSlot = (call: Call) => call.status === 'Waiting' || call.status === 'NeedsReplan';

/** The first midnight at or before the earliest call that needs a slot, or today when there is none. */
const defaultStart = (calls: readonly Call[], today: number) => {
  const requested = calls.filter(needsSlot).map((call) => Date.parse(call.requestedArrival));
  return requested.length > 0 ? midnight(Math.min(...requested)) : today;
};

/** Changes what the address holds. The page stays where the planner scrolled it. */
const useAddress = () => {
  const search = useSearch({ from: '/' });
  const navigate = useNavigate({ from: '/' });
  const change = useCallback(
    (changes: { from?: string; call?: string | undefined }, replace = false) =>
      void navigate({ search: (previous) => ({ ...previous, ...changes }), replace, resetScroll: false }),
    [navigate],
  );
  return { ...search, change };
};

/** The visible period, taken from the address or else chosen once from the calls that need a slot. */
const useStart = (today: number) => {
  const { from, change } = useAddress();
  const start = parseStart(from);
  const opening = useQuery({ ...boardQuery(today), queryKey: ['opening', today], enabled: start === undefined, gcTime: 0 });
  const chosen = opening.data ? defaultStart(opening.data.calls, today) : undefined;

  useEffect(() => {
    if (start === undefined && chosen !== undefined) {
      change({ from: new Date(chosen).toISOString() }, true);
    }
  }, [start, chosen, change]);

  const moveTo = (next: number) => {
    change({ from: new Date(next).toISOString() });
  };
  return { start, opening, moveTo };
};

/** The chosen call. It is remembered, so that it stays open when it leaves the visible period. */
const useSelection = (calls: readonly Call[]) => {
  const { call: id, change } = useAddress();
  const [remembered, setRemembered] = useState<Call>();
  const [selected] = [calls.find((call) => call.id === id), remembered]
    .filter((call) => call !== undefined)
    .filter((call) => call.id === id)
    .sort((a, b) => b.revision - a.revision);
  if (selected && selected !== remembered) {
    setRemembered(selected);
  }

  const choose = (next: string | undefined) => {
    change({ call: next });
  };
  return { selected, choose, remember: setRemembered };
};

export const useBoardBehavior = () => {
  const [now] = useState(() => Date.now());
  const today = midnight(now);
  const { start, opening, moveTo } = useStart(today);
  const shown = start ?? today;
  const board = useQuery({
    ...boardQuery(shown),
    enabled: start !== undefined,
    placeholderData: keepPreviousData,
    refetchInterval: refreshEvery,
  });
  const data = start === undefined ? undefined : board.data;
  const calls = data?.calls ?? [];
  const failed = start === undefined ? opening.isError : board.isError;

  return {
    now,
    start: shown,
    period: periodFrom(shown),
    board: data,
    waiting: calls.filter((call) => call.status === 'Waiting'),
    replan: calls.filter((call) => call.status === 'NeedsReplan'),
    loading: !failed && (data === undefined || board.isPlaceholderData),
    failed,
    retry: () => void (start === undefined ? opening.refetch() : board.refetch()),
    earlier: () => {
      moveTo(shown - day);
    },
    later: () => {
      moveTo(shown + day);
    },
    ...useSelection(calls),
  };
};

export type BoardBehavior = ReturnType<typeof useBoardBehavior>;
