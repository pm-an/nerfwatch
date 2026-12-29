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

const base = import.meta.env.VITE_API_URL ?? '';

export class ApiError extends Error {
  constructor(
    readonly status: number,
    readonly violations: readonly string[],
  ) {
    super(`The API answered ${String(status)}.`);
  }
}

async function violationsOf(response: Response): Promise<string[]> {
  try {
    const problem = (await response.json()) as { violations?: string[] };
    return problem.violations ?? [];
  } catch {
    // Not every failure has a JSON body; the status says enough then.
    return [];
  }
}

async function request<T>(path: string, init?: RequestInit): Promise<T> {
  const response = await fetch(`${base}${path}`, init);
  if (!response.ok) {
    throw new ApiError(response.status, await violationsOf(response));
  }
  return (await response.json()) as T;
}

function put<T>(path: string, body: unknown): Promise<T> {
  return request<T>(path, { method: 'PUT', headers: { 'Content-Type': 'application/json' }, body: JSON.stringify(body) });
}

export const getBoard = (from: string, to: string, signal: AbortSignal) =>
  request<Board>(`/api/board?${new URLSearchParams({ from, to }).toString()}`, { signal });

export const getSuggestion = (id: string, signal: AbortSignal) =>
  request<Schemas['SuggestionResponse']>(`/api/calls/${encodeURIComponent(id)}/suggestion`, { signal });

export const putPlan = (id: string, plan: PlanRequest) => put<Call>(`/api/calls/${encodeURIComponent(id)}/plan`, plan);

export const getDayPlan = () => request<DayPlan>('/api/day-plan');

export const putDayPlan = (stays: DayPlanStay[]) => put<Schemas['SaveDayPlanResponse']>('/api/day-plan', { stays });
