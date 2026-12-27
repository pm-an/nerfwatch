import { keepPreviousData, useQuery } from '@tanstack/react-query';
import { getRouteApi } from '@tanstack/react-router';
import { useState } from 'react';
import type { Board, Call } from '../api/client';
import { boardQuery, needsPlan, openingQuery } from '../api/queries';
import { drawChart, type Proposal } from '../chart/model';
import { useDayPlanBehavior } from '../dayPlan/useDayPlanBehavior';
import { usePlanBehavior } from '../plan/usePlanBehavior';
import type { BoardSearch } from './search';
import { DAY, parseIso, toIso, withinCalendar } from '../shared/time';

const route = getRouteApi('/');

/** The period in view. Without one in the address, the first day with work is chosen when the page opens. */
function usePeriod() {
  const { from } = route.useSearch();
  const navigate = route.useNavigate();
  const asked = from === undefined ? null : parseIso(from);
  const opening = useQuery({ ...openingQuery, enabled: asked === null });
  const chosen = asked ?? opening.data ?? null;
  const start = chosen === null ? null : withinCalendar(chosen);
  const move = (by: number) => {
    if (start !== null) {
      void navigate({ search: (search: BoardSearch) => ({ ...search, from: toIso(withinCalendar(start + by)) }) });
    }
  };
  return { start, opening, move };
}

/** The call in the address. One that was just chosen or saved stays open when its plan is outside the period. */
function useChosenCall(board: Board | undefined) {
  const { call: callId } = route.useSearch();
  const navigate = route.useNavigate();
  const [lastSeen, setLastSeen] = useState<Call | null>(null);
  const kept = lastSeen?.id === callId ? lastSeen : null;
  const choose = (call: Call | null) => {
    setLastSeen(call);
    void navigate({ search: ({ from }: BoardSearch) => ({ ...(from ? { from } : {}), ...(call ? { call: call.id } : {}) }) });
  };
  return {
    chosen: board?.calls.find((call) => call.id === callId) ?? kept,
    choose,
    forget: () => {
      setLastSeen(null);
    },
    remember: (calls: readonly Call[]) => {
      setLastSeen(calls.find((call) => call.id === callId) ?? kept);
    },
  };
}

function useHarbour() {
  const { start, opening, move } = usePeriod();
  const board = useQuery({ ...boardQuery(start ?? 0), enabled: start !== null, placeholderData: keepPreviousData });
  const failed = [opening, board].find((query) => query.isError && query.data === undefined);
  return {
    start,
    move,
    board: board.data,
    now: board.dataUpdatedAt,
    hasFailed: failed !== undefined,
    isLoading: failed === undefined && (board.isPending || board.isPlaceholderData),
    retry: () => void failed?.refetch(),
  };
}

export function useBoardBehavior() {
  const { start, move, board, now, hasFailed, isLoading, retry } = useHarbour();
  const { chosen, choose, remember, forget } = useChosenCall(board);
  const plan = usePlanBehavior({ call: chosen, berths: board?.berths ?? [], onSaved: remember, onConflict: forget });
  const dayPlan = useDayPlanBehavior(start, remember);

  const proposals = (): Proposal[] => {
    if (dayPlan.proposal) {
      return dayPlan.proposal.stays.map(({ call, stay }) => ({ call, slot: stay }));
    }
    const slot = plan.suggestion.slot;
    const isPlannedThere = slot && slot.berth === chosen?.plannedBerth && slot.arrival === chosen.plannedArrival;
    return chosen && slot && !(isPlannedThere && chosen.status === 'Planned') ? [{ call: chosen, slot }] : [];
  };

  const calls = board?.calls ?? [];
  return {
    start,
    hasFailed,
    isLoading,
    retry,
    earlier: () => {
      move(-DAY);
    },
    later: () => {
      move(DAY);
    },
    waiting: calls.filter((call) => call.status === 'Waiting'),
    toReplan: calls.filter((call) => call.status === 'NeedsReplan'),
    canPlanDay: calls.some(needsPlan) && !dayPlan.isPlanning && !dayPlan.isSaving,
    chosen,
    choose,
    chooseById: (callId: string) => {
      choose(calls.find((call) => call.id === callId) ?? null);
    },
    berths: board?.berths ?? [],
    chart: board && start !== null ? drawChart({ board, start, now, chosen, proposals: proposals() }) : null,
    plan,
    dayPlan,
  };
}

export type BoardBehavior = ReturnType<typeof useBoardBehavior>;
