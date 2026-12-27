import type { components } from './schema';

type Schemas = components['schemas'];

export type Berth = Schemas['Berth'];
export type Board = Schemas['BoardResponse'];
export type Call = Schemas['CallResponse'];
export type DayPlan = Schemas['DayPlanResponse'];
export type DayPlanStay = Schemas['DayPlanStay'];
export type Rules = Schemas['RulesResponse'];
export type TidePoint = Schemas['TidePoint'];
export type PlanRequest = Schemas['PlanCallRequest'];

export class ApiError extends Error {
  constructor(
    readonly status: number,
    readonly violations: readonly string[],
  ) {
    super(`The API answered ${String(status)}.`);
  }
}

async function violationsOf(response: Response): Promise<readonly string[]> {
  const problem = (await response.json().catch(() => null)) as { violations?: string[] } | null;
  return problem?.violations ?? [];
}

async function request<T>(url: string, method = 'GET', body?: unknown): Promise<T> {
  const content = body === undefined ? {} : { headers: { 'Content-Type': 'application/json' }, body: JSON.stringify(body) };
  const response = await fetch(url, { method, ...content });
  if (!response.ok) {
    throw new ApiError(response.status, await violationsOf(response));
  }
  return (await response.json()) as T;
}

export function getBoard(from: number, to: number): Promise<Board> {
  const period = new URLSearchParams({ from: new Date(from).toISOString(), to: new Date(to).toISOString() });
  return request(`/api/board?${period.toString()}`);
}

export function getSuggestion(callId: string): Promise<Schemas['SuggestionResponse']> {
  return request(`/api/calls/${callId}/suggestion`);
}

export function planCall(callId: string, plan: PlanRequest): Promise<Call> {
  return request(`/api/calls/${callId}/plan`, 'PUT', plan);
}

export function getDayPlan(): Promise<DayPlan> {
  return request('/api/day-plan');
}

export function saveDayPlan(stays: DayPlanStay[]): Promise<Schemas['SaveDayPlanResponse']> {
  return request('/api/day-plan', 'PUT', { stays });
}
