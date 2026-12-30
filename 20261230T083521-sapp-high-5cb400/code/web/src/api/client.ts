import type { components } from './schema';

type Schemas = components['schemas'];

export type Call = Schemas['CallResponse'];
export type Berth = Schemas['Berth'];
export type Closure = Schemas['ClosureResponse'];
export type TidePoint = Schemas['TidePoint'];
export type Rules = Schemas['RulesResponse'];
export type Slot = Schemas['SlotResponse'];
export type DayPlan = Schemas['DayPlanResponse'];
export type Stay = Schemas['DayPlanStay'];
export type Board = Schemas['BoardResponse'];

export class ApiError extends Error {
  constructor(
    readonly status: number,
    readonly violations: string[],
  ) {
    super(`The server answered ${String(status)}.`);
  }
}

function violationsOf(problem: unknown): string[] {
  return typeof problem === 'object' && problem !== null && 'violations' in problem && Array.isArray(problem.violations)
    ? problem.violations.filter((code): code is string => typeof code === 'string')
    : [];
}

async function send<T>(url: string, method = 'GET', body?: unknown): Promise<T> {
  const response = await fetch(url, {
    method,
    ...(body === undefined ? {} : { body: JSON.stringify(body), headers: { 'Content-Type': 'application/json' } }),
  });
  if (!response.ok) {
    // An error from a proxy may have no problem document.
    const problem: unknown = await response.json().catch(() => null);
    throw new ApiError(response.status, violationsOf(problem));
  }

  return (await response.json()) as T;
}

export function getBoard(from: number, to: number): Promise<Board> {
  const period = new URLSearchParams({ from: new Date(from).toISOString(), to: new Date(to).toISOString() });
  return send<Board>(`/api/board?${period.toString()}`);
}

export function getSuggestion(callId: string): Promise<Schemas['SuggestionResponse']> {
  return send(`/api/calls/${callId}/suggestion`);
}

export function putPlan(callId: string, plan: Schemas['PlanCallRequest']): Promise<Call> {
  return send(`/api/calls/${callId}/plan`, 'PUT', plan);
}

export function getDayPlan(): Promise<DayPlan> {
  return send('/api/day-plan');
}

export function putDayPlan(stays: Stay[]): Promise<Schemas['SaveDayPlanResponse']> {
  return send('/api/day-plan', 'PUT', { stays } satisfies Schemas['SaveDayPlanCommand']);
}
