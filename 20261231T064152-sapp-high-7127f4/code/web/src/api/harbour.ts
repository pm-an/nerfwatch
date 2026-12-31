import { queryOptions, skipToken, type QueryClient } from '@tanstack/react-query';
import { hoursAfter, startOfDay, toIso, VISIBLE_HOURS } from '../shared/time';
import { put, request } from './client';
import type {
  BoardResponse,
  CallResponse,
  DayPlanResponse,
  PlanCallRequest,
  SaveDayPlanCommand,
  SaveDayPlanResponse,
  SuggestionResponse,
} from './schema';

const HARBOUR = 'harbour';
const REFRESH_MILLISECONDS = 60_000;

/** Every change of the harbour shares this key, so that the board can tell that one is on its way. */
export const SAVE_KEY = ['save'];

export function saveKeyOf(callId: string): string[] {
  return [...SAVE_KEY, callId];
}

function fetchBoard(from: Date, signal: AbortSignal): Promise<BoardResponse> {
  const period = new URLSearchParams({ from: toIso(from), to: toIso(hoursAfter(from, VISIBLE_HOURS)) });
  return request<BoardResponse>(`/api/board?${period.toString()}`, { signal });
}

/** Asks nothing until the start of the period is known. */
export function boardQuery(from: Date | undefined) {
  return queryOptions({
    queryKey: [HARBOUR, 'board', from && toIso(from)],
    queryFn: from ? ({ signal }) => fetchBoard(from, signal) : skipToken,
    refetchInterval: REFRESH_MILLISECONDS,
  });
}

/** The start of the period when the address names none. It is chosen once and stays for as long as the page is open. */
export function openingPeriodQuery() {
  return queryOptions({
    queryKey: ['opening-period'],
    queryFn: async ({ signal }) => {
      const today = startOfDay(new Date());
      const { calls } = await fetchBoard(today, signal);
      const requests = calls.filter(needsPlan).map((call) => Date.parse(call.requestedArrival));
      return requests.length > 0 ? startOfDay(new Date(Math.min(...requests))) : today;
    },
    staleTime: Infinity,
    gcTime: Infinity,
  });
}

/** Asks nothing until a call is chosen. */
export function suggestionQuery(callId: string | undefined) {
  return queryOptions({
    queryKey: [HARBOUR, 'suggestion', callId],
    queryFn:
      callId === undefined
        ? skipToken
        : ({ signal }) => request<SuggestionResponse>(`/api/calls/${encodeURIComponent(callId)}/suggestion`, { signal }),
    refetchInterval: REFRESH_MILLISECONDS,
  });
}

export function needsPlan(call: CallResponse): boolean {
  return call.status === 'Waiting' || call.status === 'NeedsReplan';
}

export function refreshHarbour(client: QueryClient): Promise<void> {
  return client.invalidateQueries({ queryKey: [HARBOUR] });
}

export function savePlan(callId: string, plan: PlanCallRequest): Promise<CallResponse> {
  return put<CallResponse>(`/api/calls/${encodeURIComponent(callId)}/plan`, plan);
}

export function proposeDayPlan(): Promise<DayPlanResponse> {
  return request<DayPlanResponse>('/api/day-plan');
}

export function saveDayPlan(plan: SaveDayPlanCommand): Promise<SaveDayPlanResponse> {
  return put<SaveDayPlanResponse>('/api/day-plan', plan);
}
