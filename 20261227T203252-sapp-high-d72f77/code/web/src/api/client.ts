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
    super(`The server answered ${String(status)}.`);
  }
}

async function readViolations(response: Response): Promise<string[]> {
  const problem: unknown = await response.json().catch(() => undefined);
  const violations = typeof problem === 'object' && problem !== null && 'violations' in problem ? problem.violations : [];
  return Array.isArray(violations) ? violations.filter((code) => typeof code === 'string') : [];
}

async function request<T>(path: string, init?: RequestInit): Promise<T> {
  const response = await fetch(path, init);
  if (!response.ok) {
    throw new ApiError(response.status, await readViolations(response));
  }
  return (await response.json()) as T;
}

const put = (body: unknown): RequestInit => ({
  method: 'PUT',
  headers: { 'Content-Type': 'application/json' },
  body: JSON.stringify(body),
});

export const getBoard = (from: string, to: string) =>
  request<Board>(`/api/board?from=${encodeURIComponent(from)}&to=${encodeURIComponent(to)}`);

export const getSuggestion = (id: string) => request<Schemas['SuggestionResponse']>(`/api/calls/${encodeURIComponent(id)}/suggestion`);

export const planCall = (id: string, plan: Schemas['PlanCallRequest']) =>
  request<Call>(`/api/calls/${encodeURIComponent(id)}/plan`, put(plan));

export const proposeDayPlan = () => request<DayPlan>('/api/day-plan');

export const saveDayPlan = (stays: DayPlanStay[]) => request<Schemas['SaveDayPlanResponse']>('/api/day-plan', put({ stays }));
