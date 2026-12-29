import type { components } from './schema';

type Schemas = components['schemas'];

export type Board = Schemas['BoardResponse'];
export type Berth = Schemas['Berth'];
export type Call = Schemas['CallResponse'];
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

/** Empty when the API is served from the same origin as the board. */
const origin = import.meta.env.VITE_API_URL ?? '';

async function request<TAnswer>(path: string, init?: RequestInit): Promise<TAnswer> {
  const response = await fetch(`${origin}${path}`, init);
  if (!response.ok) {
    const problem = (await response.json().catch(() => null)) as { violations?: string[] } | null;
    throw new ApiError(response.status, problem?.violations ?? []);
  }
  return (await response.json()) as TAnswer;
}

function put<TAnswer>(path: string, body: object): Promise<TAnswer> {
  return request(path, { method: 'PUT', headers: { 'Content-Type': 'application/json' }, body: JSON.stringify(body) });
}

export const api = {
  board: (from: string, to: string, signal: AbortSignal) =>
    request<Board>(`/api/board?${new URLSearchParams({ from, to }).toString()}`, { signal }),
  suggestion: (callId: string, signal: AbortSignal) =>
    request<Schemas['SuggestionResponse']>(`/api/calls/${callId}/suggestion`, { signal }),
  planCall: (callId: string, plan: Schemas['PlanCallRequest']) => put<Call>(`/api/calls/${callId}/plan`, plan),
  proposeDayPlan: () => request<DayPlan>('/api/day-plan'),
  saveDayPlan: (stays: DayPlanStay[]) => put<Schemas['SaveDayPlanResponse']>('/api/day-plan', { stays }),
};
