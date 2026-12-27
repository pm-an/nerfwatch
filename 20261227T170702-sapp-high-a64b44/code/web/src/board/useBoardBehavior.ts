import { useMutationState, useQuery } from '@tanstack/react-query';
import { getRouteApi } from '@tanstack/react-router';
import { useState } from 'react';
import { isRefusedWith } from '../api/client';
import { boardQuery, defaultStartQuery, saveKey, suggestionQuery } from '../api/harbourQueries';
import type { CallResponse, SlotResponse } from '../api/schema';
import { describeChart, type Stay } from '../chart/chartModel';
import { passableWater } from '../chart/tide';
import { useDayPlanBehavior } from '../dayPlan/useDayPlanBehavior';
import { DAY, periodFrom } from '../shared/time';

const route = getRouteApi('/');

export function useBoardBehavior() {
  const search = route.useSearch();
  const navigate = route.useNavigate();
  const [openedAt] = useState(() => Date.now());
  const isStartChosen = search.from !== undefined;
  const defaultStart = useQuery({ ...defaultStartQuery(openedAt), enabled: !isStartChosen });
  const start = search.from === undefined ? defaultStart.data : Date.parse(search.from);
  const boardAnswer = useQuery(boardQuery(start));
  const suggestion = useQuery(suggestionQuery(search.call));
  const board = boardAnswer.data;
  const dayPlan = useDayPlanBehavior(board);
  const chosen = board?.calls.find((call) => call.id === search.call);
  const saveErrors = useMutationState({
    filters: { mutationKey: [...saveKey, search.call], status: 'error' },
    select: (save) => save.state.error,
  });
  const failed = !board && (boardAnswer.isError || defaultStart.isError);

  const show = (change: { from?: string; call?: string | undefined }) => {
    void navigate({ search: (previous) => ({ ...previous, ...change }) });
  };
  const moveBy = (time: number) => () => {
    if (start !== undefined) {
      show({ from: new Date(start + time).toISOString() });
    }
  };

  const period = start === undefined ? undefined : periodFrom(start);
  const passable = board && chosen && period ? passableWater(board.tides, board.rules, chosen.draught, period) : [];
  const slot = suggestion.data?.slot;
  const preview = chosen && slot && !dayPlan.proposal && !liesAt(chosen, slot) ? [previewOf(chosen, slot)] : [];

  return {
    status: failed ? ('failed' as const) : board && !boardAnswer.isPlaceholderData ? ('ready' as const) : ('loading' as const),
    board,
    period,
    chart:
      board && period
        ? describeChart({ board, period, passable, now: openedAt, proposed: dayPlan.proposal?.stays ?? preview })
        : undefined,
    waiting: board?.calls.filter((call) => call.status === 'Waiting') ?? [],
    toReplan: board?.calls.filter((call) => call.status === 'NeedsReplan') ?? [],
    chosen,
    chosenCallId: search.call,
    /** Someone else took the chosen call off the board while the planner was saving it. */
    isChosenGone: !chosen && isRefusedWith(saveErrors.at(-1), 409),
    passable,
    dayPlan,
    canMove: start !== undefined,
    moveEarlier: moveBy(-DAY),
    moveLater: moveBy(DAY),
    choose: (callId: string) => {
      show({ call: callId });
    },
    close: () => {
      show({ call: undefined });
    },
    retry: () => {
      void (isStartChosen || defaultStart.data !== undefined ? boardAnswer.refetch() : defaultStart.refetch());
    },
  };
}

/** Whether the suggested slot is the one the ship already has. */
const liesAt = (call: CallResponse, slot: SlotResponse) =>
  call.status === 'Planned' && call.plannedBerth === slot.berth && call.plannedArrival === slot.arrival;

function previewOf(call: CallResponse, slot: SlotResponse): Stay {
  return {
    callId: call.id,
    vessel: call.vesselName,
    berth: slot.berth,
    arrival: Date.parse(slot.arrival),
    stayMinutes: call.stayMinutes,
    isProposed: true,
  };
}
