import type { components } from './schema';

type Schemas = components['schemas'];

export type Board = Schemas['BoardResponse'];
export type Call = Schemas['CallResponse'];
export type Berth = Schemas['Berth'];
export type Closure = Schemas['ClosureResponse'];
export type TidePoint = Schemas['TidePoint'];
export type Rules = Schemas['RulesResponse'];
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

async function violationsOf(response: Response): Promise<string[]> {
  const problem: unknown = await response.json().catch(() => null);
  if (typeof problem !== 'object' || problem === null || !('violations' in problem) || !Array.isArray(problem.violations)) {
    return [];
  }
  return problem.violations.filter((code) => typeof code === 'string');
}

async function request<T>(url: string, method = 'GET', body?: unknown): Promise<T> {
  const response = await fetch(url, {
    method,
    ...(body === undefined ? {} : { body: JSON.stringify(body), headers: { 'Content-Type': 'application/json' } }),
  });
  if (!response.ok) {
    throw new ApiError(response.status, await violationsOf(response));
  }
  return (await response.json()) as T;
}

export const getBoard = (from: string, to: string): Promise<Board> =>
  request(`/api/board?${new URLSearchParams({ from, to }).toString()}`);

export const getSuggestion = (callId: string): Promise<Schemas['SuggestionResponse']> =>
  request(`/api/calls/${encodeURIComponent(callId)}/suggestion`);

export const putPlan = (callId: string, plan: Schemas['PlanCallRequest']): Promise<Call> =>
  request(`/api/calls/${encodeURIComponent(callId)}/plan`, 'PUT', plan);

export const getDayPlan = (): Promise<DayPlan> => request('/api/day-plan');

export const putDayPlan = (plan: Schemas['SaveDayPlanCommand']): Promise<Schemas['SaveDayPlanResponse']> =>
  request('/api/day-plan', 'PUT', plan);
