import { keepPreviousData, useQuery } from '@tanstack/react-query';
import { useNavigate, useSearch } from '@tanstack/react-router';
import { useEffect, useState } from 'react';
import type { Call } from '../api/client';
import { boardQuery } from '../api/queries';
import { useDayPlanBehavior } from '../dayplan/useDayPlanBehavior';
import { callControlId, chartId, focusFirst } from '../shared/focus';
import { DAY, parseIso, startOfDay, toIso } from '../time';

/** The midnight before the earliest arrival still to be planned, or else today. */
function openingPeriod(calls: Call[], today: number): number {
  const requested = calls
    .filter((call) => call.status === 'Waiting' || call.status === 'NeedsReplan')
    .map((call) => Date.parse(call.requestedArrival));
  return requested.length > 0 ? startOfDay(Math.min(...requested)) : today;
}

/** The period from the URL; without one it is chosen once and written there. */
function usePeriod() {
  const { from: written } = useSearch({ from: '/' });
  const navigate = useNavigate({ from: '/' });
  const [today] = useState(() => startOfDay(Date.now()));
  const fromUrl = written === undefined ? null : parseIso(written);
  const opening = useQuery({ ...boardQuery(today), enabled: fromUrl === null });
  const chosen = fromUrl === null && opening.data ? openingPeriod(opening.data.calls, today) : null;

  useEffect(() => {
    if (chosen !== null) {
      void navigate({ search: (search) => ({ ...search, from: toIso(chosen) }), replace: true });
    }
  }, [chosen, navigate]);

  return {
    from: fromUrl ?? chosen,
    failed: fromUrl === null && opening.isError,
    retry: () => { void opening.refetch(); },
    move: (from: number) => { void navigate({ search: (search) => ({ ...search, from: toIso(from) }) }); },
  };
}

/** The chosen call lives in the URL; closing its panel returns focus to the call. */
function useSelection() {
  const { call: selectedId } = useSearch({ from: '/' });
  const navigate = useNavigate({ from: '/' });
  return {
    selectedId,
    select: (callId: string) => {
      void navigate({ search: (search) => ({ ...search, call: callId }) });
    },
    close: () => {
      void navigate({ search: (search) => ('from' in search ? { from: search.from } : {}) }).then(() => {
        focusFirst(callControlId(selectedId ?? ''), chartId);
      });
    },
  };
}

export function useBoardPageBehavior() {
  const period = usePeriod();
  const { from } = period;
  const board = useQuery({ ...boardQuery(from ?? 0), enabled: from !== null, placeholderData: keepPreviousData });
  const selection = useSelection();
  const dayPlan = useDayPlanBehavior(from);
  const data = from === null ? undefined : board.data;
  const failed = period.failed || board.isError;
  const move = (by: number) => {
    if (from !== null) {
      period.move(from + by);
    }
  };

  return {
    from,
    board: data,
    failed,
    loading: !failed && data === undefined,
    retry: from === null ? period.retry : () => { void board.refetch(); },
    earlier: () => { move(-DAY); },
    later: () => { move(DAY); },
    waiting: data?.calls.filter((call) => call.status === 'Waiting') ?? [],
    replan: data?.calls.filter((call) => call.status === 'NeedsReplan') ?? [],
    selection,
    dayPlan,
  };
}

export type BoardPageModel = ReturnType<typeof useBoardPageBehavior>;
