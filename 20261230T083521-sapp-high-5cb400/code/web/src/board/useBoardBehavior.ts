import { keepPreviousData, useQuery } from '@tanstack/react-query';
import { getRouteApi } from '@tanstack/react-router';
import { useState } from 'react';
import type { Call } from '../api/client';
import { boardQuery, PERIOD_HOURS, suggestionQuery, type LoadedBoard } from '../api/queries';
import { suggestedShip } from '../chart/ships';
import { waterWindows } from '../chart/tide';
import { DAY, HOUR, parseIsoTime, startOfDay } from '../shared/time';

const route = getRouteApi('/');
const STEP = DAY;

/** The first midnight at or before the earliest ship that waits for a plan, or today. */
function defaultStart(calls: Call[], today: number): number {
  const asked = calls
    .filter((call) => call.status === 'Waiting' || call.status === 'NeedsReplan')
    .map((call) => Date.parse(call.requestedArrival));
  return asked.length > 0 ? startOfDay(Math.min(...asked)) : today;
}

/** The period from the URL; without one, a start chosen once when the page opens. */
function usePeriod(asked: number | null) {
  const [today] = useState(() => startOfDay(Date.now()));
  const [chosen, setChosen] = useState<number | null>(null);
  const needed = asked === null && chosen === null;
  const probe = useQuery({ ...boardQuery(today), enabled: needed });
  if (needed && probe.data) {
    setChosen(defaultStart(probe.data.calls, today));
  }

  return { from: asked ?? chosen, probe };
}

/** The chosen call, also when its plan lies outside the period on show. */
function useSelected(id: string | undefined, board: LoadedBoard | undefined): Call | undefined {
  const inView = board?.calls.find((call) => call.id === id);
  const wide = useQuery({
    // The longest period the server gives, around the one on show.
    ...boardQuery((board?.from ?? 0) - 15 * DAY, 31 * 24),
    enabled: id !== undefined && board !== undefined && !inView,
  });
  const found = inView ?? wide.data?.calls.find((call) => call.id === id);
  const [last, setLast] = useState<Call>();
  if (found && found !== last) {
    setLast(found);
  }

  // A call that has gone from the board stays on show, with what was said about it.
  return found ?? (last?.id === id ? last : undefined);
}

/** The call named in the URL, with its suggested slot and the water it can move on. */
function useSelection(board: LoadedBoard | undefined) {
  const { call: id } = route.useSearch();
  const selected = useSelected(id, board);
  const suggestion = useQuery(suggestionQuery(selected));
  if (!selected || !board) {
    return { selected: undefined, suggested: [], windows: [] };
  }

  const slot = suggestion.data?.slot;
  const repeats =
    selected.status === 'Planned' && slot?.berth === selected.plannedBerth && slot.arrival === selected.plannedArrival;
  return {
    selected,
    suggested: slot && !repeats ? [suggestedShip(selected, slot.berth, slot.arrival, board.rules)] : [],
    windows: waterWindows(board.tides, board.rules, selected.draught, board.from, board.from + PERIOD_HOURS * HOUR),
  };
}

function useNavigation(from: number | null, call: string | undefined) {
  const navigate = route.useNavigate();
  const show = (next: (start: number) => { start: number; call?: string | undefined }) => {
    if (from !== null) {
      const { start, call: chosen } = next(from);
      void navigate({ search: { from: new Date(start).toISOString(), ...(chosen ? { call: chosen } : {}) } });
    }
  };
  return {
    move: (direction: -1 | 1) => {
      show((start) => ({ start: start + direction * STEP, call }));
    },
    choose: (chosen: string) => {
      show((start) => ({ start, call: chosen }));
    },
    close: () => {
      show((start) => ({ start }));
    },
  };
}

export function useBoardBehavior() {
  const search = route.useSearch();
  const { from, probe } = usePeriod(parseIsoTime(search.from));
  const board = useQuery({ ...boardQuery(from ?? 0), enabled: from !== null, placeholderData: keepPreviousData });
  const shown = from === null ? undefined : board.data;
  const current = from === null ? probe : board;

  return {
    from,
    board: shown,
    loadedAt: board.dataUpdatedAt,
    loading: current.isPending,
    failed: current.isError,
    retry: () => {
      void current.refetch();
    },
    ...useSelection(shown),
    ...useNavigation(from, search.call),
  };
}

export type BoardBehavior = ReturnType<typeof useBoardBehavior>;
