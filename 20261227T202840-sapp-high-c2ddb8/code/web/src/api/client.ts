import type { components } from './schema';

type Schemas = components['schemas'];

export type Berth = Schemas['Berth'];
export type Board = Schemas['BoardResponse'];
export type Call = Schemas['CallResponse'];
export type Closure = Schemas['ClosureResponse'];
export type DayPlan = Schemas['DayPlanResponse'];
export type DayPlanStay = Schemas['DayPlanStay'];
export type Rules = Schemas['RulesResponse'];
export type Slot = Schemas['SlotResponse'];
export type TidePoint = Schemas['TidePoint'];

/** An answer of the API that is not a success. A request without any answer rejects with another error. */
export class ApiError extends Error {
  readonly status: number;
  readonly violations: readonly string[];

  constructor(status: number, violations: readonly string[]) {
    super(`The API answered with status ${String(status)}.`);
    this.status = status;
    this.violations = violations;
  }
}

function violationsIn(problem: unknown): string[] {
  if (typeof problem !== 'object' || problem === null || !('violations' in problem) || !Array.isArray(problem.violations)) {
    return [];
  }
  return problem.violations.filter((code): code is string => typeof code === 'string');
}

async function send<T>(path: string, init: RequestInit): Promise<T> {
  const response = await fetch(path, init);
  if (!response.ok) {
    const problem: unknown = await response.json().catch(() => null);
    throw new ApiError(response.status, violationsIn(problem));
  }
  return (await response.json()) as T;
}

const get = <T>(path: string, signal: AbortSignal) => send<T>(path, { signal });

const put = <T>(path: string, body: unknown) =>
  send<T>(path, { method: 'PUT', headers: { 'Content-Type': 'application/json' }, body: JSON.stringify(body) });

export const api = {
  board: (from: string, to: string, signal: AbortSignal) =>
    get<Board>(`/api/board?${new URLSearchParams({ from, to }).toString()}`, signal),
  suggestion: (callId: string, signal: AbortSignal) =>
    get<Schemas['SuggestionResponse']>(`/api/calls/${encodeURIComponent(callId)}/suggestion`, signal),
  planCall: (callId: string, plan: Schemas['PlanCallRequest']) => put<Call>(`/api/calls/${encodeURIComponent(callId)}/plan`, plan),
  proposeDayPlan: () => send<DayPlan>('/api/day-plan', {}),
  saveDayPlan: (plan: Schemas['SaveDayPlanCommand']) => put<Schemas['SaveDayPlanResponse']>('/api/day-plan', plan),
};
