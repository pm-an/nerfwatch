import { keepPreviousData, useQuery } from '@tanstack/react-query';
import { getRouteApi } from '@tanstack/react-router';
import { useState } from 'react';
import type { Call } from '../api/client';
import { boardQuery, suggestionQuery, surroundingsQuery } from '../api/queries';
import { DAY, startOfDay, toIso } from '../shared/time';

const route = getRouteApi('/');

function defaultFrom(calls: readonly Call[], today: number) {
  const open = calls
    .filter((call) => call.status === 'Waiting' || call.status === 'NeedsReplan')
    .map((call) => Date.parse(call.requestedArrival));
  return open.length > 0 ? startOfDay(Math.min(...open)) : today;
}

/** The start of the visible period: the one in the URL, or else the default chosen when the page opened. */
function usePeriodStart(urlFrom: string | undefined) {
  const [today] = useState(() => startOfDay(Date.now()));
  const [chosen, setChosen] = useState<number | null>(null);
  const fromUrl = urlFrom === undefined ? null : Date.parse(urlFrom);
  const discovery = useQuery({ ...boardQuery(today), enabled: fromUrl === null && chosen === null });
  if (fromUrl === null && chosen === null && discovery.data) {
    setChosen(defaultFrom(discovery.data.calls, today));
  }

  return { from: fromUrl ?? chosen, discovery };
}

/**
 * The chosen call in the newest state seen of it, also when it has been planned outside the visible
 * period. A call that has left the board, because it was cancelled or moved far away, is reported as
 * gone with what was last known, so that what the planner was doing stays on screen.
 */
function useSelectedCall(id: string | undefined, from: number | null, inView: readonly Call[] | undefined) {
  const [seen, setSeen] = useState<Call>();
  const visible = inView?.find((call) => call.id === id);
  const surroundings = useQuery({
    ...surroundingsQuery(from ?? 0),
    enabled: id !== undefined && from !== null && inView !== undefined && !visible,
  });
  const around = surroundings.data?.calls.find((call) => call.id === id);

  // Revisions only grow, so the highest one is the newest, whichever answer it came in.
  let selected: Call | undefined;
  for (const call of [visible, around, seen]) {
    if (call && call.id === id && call.revision > (selected?.revision ?? 0)) {
      selected = call;
    }
  }

  if (selected && selected !== seen) {
    setSeen(selected);
  }

  const gone = !visible && !around && surroundings.isSuccess && !surroundings.isFetching;
  return { selected, gone };
}

export function useBoardBehavior() {
  const { from: urlFrom, call: selectedId } = route.useSearch();
  const navigate = route.useNavigate();
  const { from, discovery } = usePeriodStart(urlFrom);
  const board = useQuery({ ...boardQuery(from ?? 0), enabled: from !== null, placeholderData: keepPreviousData });
  const { selected, gone } = useSelectedCall(selectedId, from, board.data?.calls);
  const suggestion = useQuery({ ...suggestionQuery(selected?.id ?? ''), enabled: selected !== undefined });

  const calls = board.data?.calls ?? [];
  const byRequest = (status: Call['status']) =>
    calls
      .filter((call) => call.status === status)
      .sort((one, other) => Date.parse(one.requestedArrival) - Date.parse(other.requestedArrival));

  const show = (change: { from?: number; call?: string | undefined }) => {
    const start = change.from ?? from;
    const call = 'call' in change ? change.call : selectedId;
    void navigate({
      search: { ...(start === null ? {} : { from: toIso(start) }), ...(call === undefined ? {} : { call }) },
    });
  };

  return {
    from,
    data: board.data,
    waiting: byRequest('Waiting'),
    replan: byRequest('NeedsReplan'),
    selected,
    gone,
    slot: selected && !gone ? (suggestion.data?.slot ?? null) : null,
    loading: !board.data && (discovery.isFetching || board.isFetching || !(discovery.isError || board.isError)),
    failed: board.isError || (from === null && discovery.isError),
    retry: () => {
      void (from === null ? discovery.refetch() : board.refetch());
    },
    move: (days: number) => {
      if (from !== null) {
        show({ from: from + days * DAY });
      }
    },
    choose: (call: string | undefined) => {
      show({ call });
    },
  };
}

export type BoardModel = ReturnType<typeof useBoardBehavior>;
