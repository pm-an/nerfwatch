import type { BoardResponse, CallResponse, DayPlanResponse, PlanCallRequest, SaveDayPlanCommand, SaveDayPlanResponse, SuggestionResponse } from './schema';

/** An answer of the API that is not a success. */
export class ApiError extends Error {
  readonly status: number;
  readonly violations: string[];

  constructor(status: number, violations: string[]) {
    super(`The API answered with status ${String(status)}.`);
    this.name = 'ApiError';
    this.status = status;
    this.violations = violations;
  }
}

export function isRefusedWith(error: unknown, ...statuses: number[]): error is ApiError {
  return error instanceof ApiError && statuses.includes(error.status);
}

export const fetchBoard = (from: string, to: string, signal: AbortSignal) =>
  send<BoardResponse>(`/api/board?${new URLSearchParams({ from, to }).toString()}`, { signal });

export const fetchSuggestion = (callId: string, signal: AbortSignal) =>
  send<SuggestionResponse>(`/api/calls/${encodeURIComponent(callId)}/suggestion`, { signal });

export const savePlan = (callId: string, plan: PlanCallRequest) =>
  send<CallResponse>(`/api/calls/${encodeURIComponent(callId)}/plan`, put(plan));

export const fetchDayPlan = () => send<DayPlanResponse>('/api/day-plan', {});

export const saveDayPlan = (plan: SaveDayPlanCommand) => send<SaveDayPlanResponse>('/api/day-plan', put(plan));

const put = (body: unknown): RequestInit => ({
  method: 'PUT',
  headers: { 'Content-Type': 'application/json' },
  body: JSON.stringify(body),
});

async function send<T>(address: string, init: RequestInit): Promise<T> {
  const response = await fetch(address, init);
  if (!response.ok) {
    throw new ApiError(response.status, readViolations(await response.json().catch(() => null)));
  }
  return (await response.json()) as T;
}

function readViolations(problem: unknown): string[] {
  if (typeof problem !== 'object' || problem === null || !('violations' in problem) || !Array.isArray(problem.violations)) {
    return [];
  }
  return problem.violations.filter((code) => typeof code === 'string');
}
