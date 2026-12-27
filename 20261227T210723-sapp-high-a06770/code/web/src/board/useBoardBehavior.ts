import { keepPreviousData, useQuery } from '@tanstack/react-query';
import { useNavigate, useSearch } from '@tanstack/react-router';
import { useState } from 'react';
import { boardQuery, fetchPeriod } from '../api/queries';
import type { BoardResponse, CallResponse } from '../api/schema';
import { clampStart, DAY, midnightAtOrBefore, toIso } from '../time';

export const needsPlan = (call: CallResponse) => call.status === 'Waiting' || call.status === 'NeedsReplan';

/** The midnight before the earliest request that still needs a plan, or today. */
function startFor(board: BoardResponse, today: number): number {
  const requests = board.calls.filter(needsPlan).map((call) => Date.parse(call.requestedArrival));
  return clampStart(requests.length > 0 ? midnightAtOrBefore(Math.min(...requests)) : today);
}

/** Chosen once, when the page opens without a start of its own. */
function useOpeningStart(needed: boolean) {
  return useQuery({
    queryKey: ['opening'],
    queryFn: async () => {
      const today = midnightAtOrBefore(Date.now());
      return startFor(await fetchPeriod(today), today);
    },
    enabled: needed,
    staleTime: Infinity,
    gcTime: Infinity,
  });
}

/** The call named in the URL, remembered so that its panel survives when it leaves the period. */
function useSelected(board: BoardResponse | undefined, id: string | undefined): CallResponse | undefined {
  const found = board?.calls.find((call) => call.id === id);
  const [remembered, setRemembered] = useState(found);
  if (found && found !== remembered) {
    setRemembered(found);
  }
  return found ?? (remembered?.id === id ? remembered : undefined);
}

export function useBoardBehavior() {
  const search = useSearch({ from: '/' });
  const navigate = useNavigate({ from: '/' });
  const opening = useOpeningStart(search.from === undefined);
  const from = search.from === undefined ? opening.data : clampStart(Date.parse(search.from));
  const board = useQuery({ ...boardQuery(from ?? 0), enabled: from !== undefined, placeholderData: keepPreviousData });
  const selected = useSelected(board.data, search.call);
  const calls = board.data?.calls ?? [];

  const move = (by: number) => {
    if (from !== undefined) {
      void navigate({ search: { ...search, from: toIso(clampStart(from + by)) } });
    }
  };

  return {
    board: board.data,
    from,
    failed: board.isError || opening.isError,
    loading: board.isFetching || opening.isFetching,
    selected,
    selectedId: search.call,
    waiting: calls.filter((call) => call.status === 'Waiting'),
    replan: calls.filter((call) => call.status === 'NeedsReplan'),
    names: new Map(calls.map((call) => [call.id, call.vesselName])),
    retry: () => {
      void (from === undefined ? opening.refetch() : board.refetch());
    },
    earlier: () => {
      move(-DAY);
    },
    later: () => {
      move(DAY);
    },
    choose: (call: string) => {
      // The period goes along, so that the link shows the same board.
      void navigate({ search: { ...(from === undefined ? {} : { from: toIso(from) }), call }, replace: false });
    },
    close: () => {
      void navigate({ search: search.from === undefined ? {} : { from: search.from } });
    },
  };
}

export type BoardModel = ReturnType<typeof useBoardBehavior>;
