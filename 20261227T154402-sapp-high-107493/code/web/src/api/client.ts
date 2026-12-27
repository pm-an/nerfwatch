import type { components } from './schema';

type Schemas = components['schemas'];

export type Board = Schemas['BoardResponse'];
export type Berth = Schemas['Berth'];
export type Call = Schemas['CallResponse'];
export type Rules = Schemas['RulesResponse'];
export type Slot = Schemas['SlotResponse'];
export type Stay = Schemas['DayPlanStay'];

export class ApiError extends Error {
  constructor(
    readonly status: number,
    readonly violations: readonly string[],
  ) {
    super(`The API answered ${String(status)}.`);
  }
}

async function violationsOf(response: Response): Promise<string[]> {
  const problem: unknown = await response.json();
  return typeof problem === 'object' && problem !== null && 'violations' in problem && Array.isArray(problem.violations)
    ? problem.violations.filter((code): code is string => typeof code === 'string')
    : [];
}

async function request<T>(url: string, init?: RequestInit): Promise<T> {
  const response = await fetch(url, init);
  if (!response.ok) {
    throw new ApiError(response.status, response.status === 422 ? await violationsOf(response) : []);
  }

  return (await response.json()) as T;
}

function put<T>(url: string, body: unknown): Promise<T> {
  return request<T>(url, { method: 'PUT', headers: { 'Content-Type': 'application/json' }, body: JSON.stringify(body) });
}

const callUrl = (callId: string) => `/api/calls/${encodeURIComponent(callId)}`;

export const api = {
  board: (from: string, to: string) => request<Board>(`/api/board?${new URLSearchParams({ from, to }).toString()}`),
  suggestion: (callId: string) => request<Schemas['SuggestionResponse']>(`${callUrl(callId)}/suggestion`),
  plan: (callId: string, body: Schemas['PlanCallRequest']) => put<Call>(`${callUrl(callId)}/plan`, body),
  dayPlan: () => request<Schemas['DayPlanResponse']>('/api/day-plan'),
  saveDayPlan: (stays: Stay[]) => put<Schemas['SaveDayPlanResponse']>('/api/day-plan', { stays }),
};
