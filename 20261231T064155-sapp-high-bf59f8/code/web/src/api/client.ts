import type { components } from './schema';

type Schemas = components['schemas'];

export type Board = Schemas['BoardResponse'];
export type Call = Schemas['CallResponse'];
export type Berth = Schemas['Berth'];
export type Closure = Schemas['ClosureResponse'];
export type Rules = Schemas['RulesResponse'];
export type TidePoint = Schemas['TidePoint'];
export type Slot = Schemas['SlotResponse'];
export type DayPlan = Schemas['DayPlanResponse'];
export type DayPlanStay = Schemas['DayPlanStay'];

export class ApiError extends Error {
  constructor(
    readonly status: number,
    readonly violations: readonly string[],
  ) {
    super(`The API answered ${String(status)}.`);
  }
}

function violationsOf(problem: unknown): string[] {
  const list = typeof problem === 'object' && problem !== null && 'violations' in problem ? problem.violations : [];
  return Array.isArray(list) ? list.filter((code) => typeof code === 'string') : [];
}

async function request<T>(url: string, init: RequestInit): Promise<T> {
  const response = await fetch(url, init);
  if (!response.ok) {
    const problem: unknown = await response.json().catch(() => null);
    throw new ApiError(response.status, violationsOf(problem));
  }

  return (await response.json()) as T;
}

const get = <T>(url: string, signal?: AbortSignal) => request<T>(url, signal ? { signal } : {});

const put = <T>(url: string, body: unknown) =>
  request<T>(url, { method: 'PUT', headers: { 'Content-Type': 'application/json' }, body: JSON.stringify(body) });

export const api = {
  board: (from: string, to: string, signal?: AbortSignal) =>
    get<Board>(`/api/board?${new URLSearchParams({ from, to }).toString()}`, signal),
  suggestion: (callId: string, signal?: AbortSignal) =>
    get<Schemas['SuggestionResponse']>(`/api/calls/${encodeURIComponent(callId)}/suggestion`, signal),
  planCall: (callId: string, plan: Schemas['PlanCallRequest']) =>
    put<Call>(`/api/calls/${encodeURIComponent(callId)}/plan`, plan),
  dayPlan: () => get<DayPlan>('/api/day-plan'),
  saveDayPlan: (plan: Schemas['SaveDayPlanCommand']) => put<Schemas['SaveDayPlanResponse']>('/api/day-plan', plan),
};
