import type { components } from './schema';

type Schemas = components['schemas'];
export type Board = Schemas['BoardResponse'];
export type Berth = Schemas['Berth'];
export type Call = Schemas['CallResponse'];
export type Closure = Schemas['ClosureResponse'];
export type DayPlan = Schemas['DayPlanResponse'];
export type DayPlanStay = Schemas['DayPlanStay'];
export type Rules = Schemas['RulesResponse'];
export type Slot = Schemas['SlotResponse'];
export type TidePoint = Schemas['TidePoint'];

export class ApiError extends Error {
  constructor(
    readonly status: number,
    readonly violations: string[],
  ) {
    super(`The API answered with ${String(status)}.`);
  }
}

async function readViolations(response: Response): Promise<string[]> {
  const problem = (await response.json().catch(() => null)) as { violations?: string[] } | null;
  return problem?.violations ?? [];
}

async function send<T>(address: string, init?: RequestInit): Promise<T> {
  const response = await fetch(address, init);
  if (!response.ok) {
    throw new ApiError(response.status, await readViolations(response));
  }
  return (await response.json()) as T;
}

function put<T>(address: string, body: unknown): Promise<T> {
  return send<T>(address, { method: 'PUT', headers: { 'Content-Type': 'application/json' }, body: JSON.stringify(body) });
}

export const api = {
  board: (from: string, to: string) => send<Board>(`/api/board?${new URLSearchParams({ from, to }).toString()}`),
  suggestion: (id: string) => send<Schemas['SuggestionResponse']>(`/api/calls/${id}/suggestion`),
  plan: (id: string, request: Schemas['PlanCallRequest']) => put<Call>(`/api/calls/${id}/plan`, request),
  dayPlan: () => send<DayPlan>('/api/day-plan'),
  saveDayPlan: (request: Schemas['SaveDayPlanCommand']) => put<Schemas['SaveDayPlanResponse']>('/api/day-plan', request),
};
