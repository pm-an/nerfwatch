import { keepPreviousData, useMutationState, useQuery } from '@tanstack/react-query';
import { getRouteApi } from '@tanstack/react-router';
import { isConflict } from '../api/harbourApi';
import type { CallResponse } from '../api/schema';
import { boardQuery, openingQuery, PERIOD, savingCall, surroundingsQuery } from '../harbour/queries';
import type { TimeSpan } from '../harbour/tide';
import type { BoardSearch } from '../router';
import { DAY, parsePeriodStart } from '../time/time';

const route = getRouteApi('/');

function usePeriod() {
  const search = route.useSearch();
  const navigate = route.useNavigate();
  const chosen = parsePeriodStart(search.from);
  const opening = useQuery({ ...openingQuery, enabled: chosen === null });
  const from = chosen ?? opening.data ?? null;
  const moveBy = (time: number) => {
    if (from !== null) {
      void navigate({ search: (previous) => ({ ...previous, from: new Date(from + time).toISOString() }) });
    }
  };
  return { from, opening, moveEarlier: () => { moveBy(-DAY); }, moveLater: () => { moveBy(DAY); } };
}

function useChosenCall(calls: readonly CallResponse[] | undefined, from: number | null) {
  const { call: callId } = route.useSearch();
  const navigate = route.useNavigate();
  const onBoard = calls?.find((call) => call.id === callId);
  const isElsewhere = callId !== undefined && calls !== undefined && onBoard === undefined;
  // Loaded along with the choice, so that the call stays in sight when someone else plans it outside the visible period.
  const surroundings = useQuery({ ...surroundingsQuery(from ?? 0), enabled: callId !== undefined && from !== null });
  const lastSave = useMutationState({
    filters: { mutationKey: savingCall(callId ?? ''), exact: true },
    select: (mutation) => mutation.state.error,
  }).at(-1);
  return {
    callId,
    call: onBoard ?? (isElsewhere ? surroundings.data?.calls.find((call) => call.id === callId) : undefined),
    isMissing: isElsewhere && !surroundings.isPending,
    wasTakenAway: isConflict(lastSave ?? null),
    choose: (id: string) => { void navigate({ search: (previous) => ({ ...previous, call: id }) }); },
    close: () => { void navigate({ search: ({ from: start }: BoardSearch): BoardSearch => (start === undefined ? {} : { from: start }) }); },
  };
}

export function useBoardBehavior() {
  const { from, opening, moveEarlier, moveLater } = usePeriod();
  const board = useQuery({ ...boardQuery(from ?? 0), enabled: from !== null, placeholderData: keepPreviousData });
  const isCurrent = board.data !== undefined && !board.isPlaceholderData;
  const chosen = useChosenCall(isCurrent ? board.data.calls : undefined, from);
  const source = from === null ? opening : board;
  const period: TimeSpan | null = from === null ? null : { from, to: from + PERIOD };
  return {
    period,
    board: board.data,
    /** False while the board of another period is still on the screen. */
    isCurrent,
    loadedAt: board.dataUpdatedAt,
    isLoading: !source.isError && !isCurrent,
    hasFailed: source.isError,
    retry: () => { void source.refetch(); },
    moveEarlier,
    moveLater,
    chosen,
  };
}

export type BoardBehavior = ReturnType<typeof useBoardBehavior>;
