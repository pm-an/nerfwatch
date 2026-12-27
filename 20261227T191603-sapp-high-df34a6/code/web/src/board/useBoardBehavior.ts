import { keepPreviousData, useQuery } from '@tanstack/react-query';
import { getRouteApi } from '@tanstack/react-router';
import { useState } from 'react';
import { boardQuery, distantCallQuery, isOpen, openingStartQuery, visiblePeriod } from '../api/queries';
import type { CallResponse } from '../api/schema';
import { DAY, clampStart, readIso, toIso } from '../shared/time';

const route = getRouteApi('/');

export function useBoardBehavior() {
  const { from, call: chosenId } = route.useSearch();
  const navigate = route.useNavigate();
  const [clickedId, setClickedId] = useState<string | null>(null);
  const [lostCall, setLostCall] = useState(false);

  const asked = readIso(from);
  const opening = useQuery({ ...openingStartQuery(), enabled: asked === null });
  const start = clampStart(asked ?? opening.data ?? 0);
  const isStartKnown = asked !== null || opening.data !== undefined;
  const board = useQuery({ ...boardQuery(start), enabled: isStartKnown, placeholderData: keepPreviousData });

  const calls = board.data?.calls ?? [];
  const nearby = calls.find((call) => call.id === chosenId);
  const distant = useQuery({
    ...distantCallQuery(chosenId ?? '', start),
    enabled: chosenId !== undefined && board.isSuccess && !board.isPlaceholderData && !nearby,
  });

  const show = (period: number, callId: string | undefined) => {
    void navigate({ search: { from: toIso(period), ...(callId ? { call: callId } : {}) }, resetScroll: false });
  };
  const move = (days: number) => {
    show(clampStart(start + days * DAY), chosenId);
  };
  const choose = (call: CallResponse) => {
    setClickedId(call.id);
    setLostCall(false);
    show(start, call.id);
  };
  const close = () => {
    show(start, undefined);
  };

  return {
    period: visiblePeriod(start),
    isStartKnown,
    data: board.data,
    isLoading: !board.isError && !opening.isError && (!board.data || board.isPlaceholderData),
    hasFailed: board.isError || (asked === null && opening.isError),
    retry: () => {
      void (isStartKnown ? board.refetch() : opening.refetch());
    },
    waiting: calls.filter((call) => call.status === 'Waiting'),
    replan: calls.filter((call) => call.status === 'NeedsReplan'),
    openCalls: calls.filter(isOpen),
    chosen: nearby ?? distant.data ?? null,
    /** The planner opened the call here, not through a link, so the focus may follow. */
    wasClicked: clickedId !== null && clickedId === chosenId,
    lostCall,
    earlier: () => {
      move(-1);
    },
    later: () => {
      move(1);
    },
    choose,
    close,
    loseCall: () => {
      setLostCall(true);
      close();
    },
  };
}

export type BoardBehavior = ReturnType<typeof useBoardBehavior>;
