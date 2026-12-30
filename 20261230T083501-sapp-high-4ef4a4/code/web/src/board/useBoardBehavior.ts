import { keepPreviousData, useQuery } from '@tanstack/react-query';
import { getRouteApi } from '@tanstack/react-router';
import { useRef, useState } from 'react';
import type { Board, Call } from '../api/client';
import { useSuggestion } from '../api/queries';
import { useDayPlanBehavior } from '../dayPlan/useDayPlanBehavior';
import { plannedStays, proposedStays, type Stay } from '../harbour/stays';
import { boardOptions, usePeriod } from './usePeriod';

const route = getRouteApi('/');

export type Saved = { kind: 'call'; call: Call } | { kind: 'day'; count: number };

/** The suggested slot as a stay, unless the ship already lies there. */
function useSuggestedStays(board: Board | undefined, chosen: Call | undefined): Stay[] {
  const { data } = useSuggestion(chosen?.id);
  const slot = data?.slot;
  if (!board || !chosen || !slot) {
    return [];
  }
  const isThere = plannedStays([chosen], board.rules).some(
    ({ berth, arrival }) => berth === slot.berth && arrival === Date.parse(slot.arrival),
  );
  const stay = { ...slot, callId: chosen.id, expectedRevision: chosen.revision };
  return isThere ? [] : proposedStays([stay], [chosen], board.rules);
}

export function useBoardBehavior() {
  const navigate = route.useNavigate();
  const { call: chosenId } = route.useSearch();
  const [saved, setSaved] = useState<Saved | null>(null);
  const deskRef = useRef<HTMLDivElement>(null);
  const { period, onMove, hasFailed: hasNoPeriod, onRetry: onRetryPeriod } = usePeriod();
  const query = useQuery({ ...boardOptions(period), placeholderData: keepPreviousData });
  const board = query.data;
  const chosen = board?.calls.find((call) => call.id === chosenId);

  // Moves the focus to the desk beside the chart, where the answer to the last action appears.
  const showDesk = (result: Saved | null) => {
    setSaved(result);
    deskRef.current?.focus();
  };
  const dayPlan = useDayPlanBehavior(board, (count) => {
    showDesk({ kind: 'day', count });
  });
  const suggested = useSuggestedStays(board, chosen);

  const choose = (call: string | undefined) => {
    void navigate({ search: (search) => ({ ...search, call }) });
  };
  const hasFailed = hasNoPeriod || (query.isError && !query.isFetching);
  return {
    board,
    period,
    chosenId,
    chosen,
    saved,
    deskRef,
    dayPlan: {
      ...dayPlan,
      onAsk: () => {
        setSaved(null);
        dayPlan.onAsk();
      },
    },
    proposed: dayPlan.isOpen ? dayPlan.stays : suggested,
    waiting: board?.calls.filter((call) => call.status === 'Waiting') ?? [],
    replan: board?.calls.filter((call) => call.status === 'NeedsReplan') ?? [],
    isLoading: !hasFailed && (board === undefined || query.isPlaceholderData),
    hasFailed,
    onRetry: () => {
      if (period) {
        void query.refetch();
      } else {
        onRetryPeriod();
      }
    },
    onMove,
    onChoose: (callId: string) => {
      choose(callId);
      showDesk(null);
    },
    onPlanned: (call: Call) => {
      choose(undefined);
      showDesk({ kind: 'call', call });
    },
  };
}

export type BoardProps = ReturnType<typeof useBoardBehavior>;
