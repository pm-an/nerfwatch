import { queryOptions, type QueryClient } from '@tanstack/react-query';
import { clampToCalendar, PERIOD } from '../board/period';
import { request } from './client';
import type { components } from './schema';

type Schemas = components['schemas'];

export type Berth = Schemas['Berth'];
export type Board = Schemas['BoardResponse'];
export type Call = Schemas['CallResponse'];
export type Closure = Schemas['ClosureResponse'];
export type DayPlan = Schemas['DayPlanResponse'];
export type DayPlanStay = Schemas['DayPlanStay'];
export type PlanRequest = Schemas['PlanCallRequest'];
export type Rules = Schemas['RulesResponse'];
export type Slot = Schemas['SlotResponse'];
export type TidePoint = Schemas['TidePoint'];

/** Shared by every mutation that saves a plan, so that only one runs at a time. */
export const SAVE = ['save'] as const;

export function getBoard(from: number, to: number): Promise<Board> {
  const period = new URLSearchParams({
    from: new Date(clampToCalendar(from)).toISOString(),
    to: new Date(clampToCalendar(to)).toISOString(),
  });
  return request<Board>(`/api/board?${period.toString()}`);
}

export const boardQuery = (from: number) =>
  queryOptions({
    queryKey: ['board', from],
    queryFn: async () => ({ from, board: await getBoard(from, from + PERIOD) }),
  });

export const callKey = (id: string | undefined) => ['board', 'call', id] as const;

export const getSuggestion = (id: string) => request<Schemas['SuggestionResponse']>(`/api/calls/${id}/suggestion`);

export const planCall = (id: string, plan: PlanRequest) => request<Call>(`/api/calls/${id}/plan`, 'PUT', plan);

export const getDayPlan = () => request<DayPlan>('/api/day-plan');

export const saveDayPlan = (stays: DayPlanStay[]) =>
  request<Schemas['SaveDayPlanResponse']>('/api/day-plan', 'PUT', { stays });

export async function refreshHarbour(client: QueryClient): Promise<void> {
  await Promise.all([
    client.invalidateQueries({ queryKey: ['board'] }),
    client.invalidateQueries({ queryKey: ['suggestion'] }),
  ]);
}
