import type { components } from './schema';

type Schemas = components['schemas'];
export type Board = Schemas['BoardResponse'];
export type Berth = Schemas['Berth'];
export type Call = Schemas['CallResponse'];
export type Rules = Schemas['RulesResponse'];
export type TidePoint = Schemas['TidePoint'];
export type Suggestion = Schemas['SuggestionResponse'];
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

export const isStatus = (error: unknown, ...statuses: number[]) => error instanceof ApiError && statuses.includes(error.status);

async function violationsOf(response: Response): Promise<string[]> {
  const problem: unknown = await response.json().catch(() => null);
  const violations: unknown = typeof problem === 'object' && problem !== null && 'violations' in problem ? problem.violations : [];
  return Array.isArray(violations) ? violations.filter((code) => typeof code === 'string') : [];
}

async function request(path: string, init: RequestInit = {}): Promise<unknown> {
  const response = await fetch(path, init);
  if (!response.ok) {
    throw new ApiError(response.status, await violationsOf(response));
  }
  return response.json();
}

const put = (path: string, body: unknown) =>
  request(path, { method: 'PUT', headers: { 'Content-Type': 'application/json' }, body: JSON.stringify(body) });

export const getBoard = (from: string, to: string, signal: AbortSignal) =>
  request(`/api/board?${new URLSearchParams({ from, to }).toString()}`, { signal }) as Promise<Board>;

export const getSuggestion = (callId: string, signal: AbortSignal) =>
  request(`/api/calls/${callId}/suggestion`, { signal }) as Promise<Suggestion>;

export const putPlan = (callId: string, body: Schemas['PlanCallRequest']) => put(`/api/calls/${callId}/plan`, body) as Promise<Call>;

export const getDayPlan = () => request('/api/day-plan') as Promise<DayPlan>;

export const putDayPlan = (stays: DayPlanStay[]) => put('/api/day-plan', { stays }) as Promise<Schemas['SaveDayPlanResponse']>;
