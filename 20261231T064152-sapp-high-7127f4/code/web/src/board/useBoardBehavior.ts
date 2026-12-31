import { keepPreviousData, useMutationState, useQuery } from '@tanstack/react-query';
import { getRouteApi } from '@tanstack/react-router';
import { isConflict } from '../api/client';
import { boardQuery, needsPlan, openingPeriodQuery, saveKeyOf, suggestionQuery } from '../api/harbour';
import type { BoardResponse, CallResponse, SlotResponse } from '../api/schema';
import { plannedStaysOf, previewOf } from '../chart/stays';
import { useDayPlanBehavior } from '../day-plan/useDayPlanBehavior';
import { callElementId, focusElement } from '../shared/focus';
import type { BoardSearch } from '../router';
import { hoursAfter, parseIso, toIso } from '../shared/time';

const MOVE_HOURS = 24;
const route = getRouteApi('/');
const noBoard: BoardResponse = { berths: [], calls: [], closures: [], tides: [], rules: [] };

export function useBoardBehavior() {
  const search = route.useSearch();
  const { from, query, isFailed, retry } = useHarbour(search.from);
  const board = query.data ?? noBoard;
  const dayPlan = useDayPlanBehavior(from);

  const selected = board.calls.find((call) => call.id === search.call);
  const suggestion = useQuery(suggestionQuery(selected?.id));
  const suggested = selected && suggestion.data?.slot ? previewsOf(selected, suggestion.data.slot) : [];
  const previews = dayPlan.proposal ? dayPlan.proposal.stays : suggested;
  const saveErrors = useMutationState({
    filters: { mutationKey: saveKeyOf(search.call ?? '') },
    select: (mutation) => mutation.state.error,
  });

  return {
    from,
    board: query.data,
    readAt: new Date(query.dataUpdatedAt),
    isLoading: !isFailed && (query.data === undefined || query.isPlaceholderData),
    isFailed,
    retry,
    waiting: board.calls.filter((call) => call.status === 'Waiting'),
    toReplan: board.calls.filter((call) => call.status === 'NeedsReplan'),
    canPlanDay: board.calls.some(needsPlan),
    stays: [...plannedStaysOf(board.calls), ...previews],
    selectedId: search.call,
    selected,
    // The plan of a ship that someone else cancelled is gone, and with it the place that would tell about the conflict.
    isGoneByConflict: isConflict(saveErrors.at(-1)),
    dayPlan,
    ...useBoardMoves(from, search.call),
  };
}

/** Everything that changes the address of the board. */
function useBoardMoves(from: Date | undefined, selectedId: string | undefined) {
  const navigate = route.useNavigate();

  function move(hours: number) {
    if (from) {
      const next = toIso(hoursAfter(from, hours));
      void navigate({ resetScroll: false, search: (previous) => ({ ...previous, from: next }) });
    }
  }

  return {
    showEarlier: () => {
      move(-MOVE_HOURS);
    },
    showLater: () => {
      move(MOVE_HOURS);
    },
    choose: (callId: string) => {
      void navigate({ resetScroll: false, search: (previous) => ({ ...previous, call: callId }) });
    },
    closePlan: () => {
      if (selectedId !== undefined) {
        focusElement(callElementId(selectedId));
      }
      void navigate({ resetScroll: false, search: ({ from: shown }: BoardSearch) => (shown === undefined ? {} : { from: shown }) });
    },
  };
}

/** The board of the period in the address, or of the one chosen when the page opened. */
function useHarbour(shownFrom: string | undefined) {
  const opening = useQuery({ ...openingPeriodQuery(), enabled: shownFrom === undefined });
  const from = shownFrom === undefined ? opening.data : parseIso(shownFrom);
  const query = useQuery({ ...boardQuery(from), placeholderData: keepPreviousData });
  const hasNoPeriod = shownFrom === undefined && opening.isError;
  return {
    from,
    query,
    isFailed: query.isError || hasNoPeriod,
    retry: () => void (hasNoPeriod ? opening.refetch() : query.refetch()),
  };
}

/** A slot where the ship already has its place needs no preview. */
function previewsOf(call: CallResponse, slot: SlotResponse) {
  const preview = previewOf(call, slot);
  const isPlace = plannedStaysOf([call]).some((stay) => stay.berth === slot.berth && stay.arrival.getTime() === preview.arrival.getTime());
  return isPlace ? [] : [preview];
}
