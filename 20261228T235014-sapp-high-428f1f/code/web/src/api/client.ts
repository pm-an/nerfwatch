import type { BoardResponse, CallResponse, DayPlanResponse, DayPlanStay, PlanCallRequest, SuggestionResponse } from './schema';

/** An answer above 399. A request that never got an answer fails with another error. */
export class ApiError extends Error {
  constructor(
    readonly status: number,
    readonly violations: string[],
  ) {
    super(`The API answered ${String(status)}.`);
  }
}

export function isAnswered(error: Error, ...statuses: number[]): boolean {
  return error instanceof ApiError && statuses.includes(error.status);
}

function violationsIn(problem: unknown): string[] {
  if (typeof problem !== 'object' || problem === null || !('violations' in problem) || !Array.isArray(problem.violations)) {
    return [];
  }
  return problem.violations.filter((code) => typeof code === 'string');
}

async function request<T>(path: string, init: RequestInit): Promise<T> {
  const response = await fetch(path, init);
  if (!response.ok) {
    const problem: unknown = await response.json().catch(() => null);
    throw new ApiError(response.status, violationsIn(problem));
  }
  return (await response.json()) as T;
}

function put<T>(path: string, body: unknown): Promise<T> {
  return request<T>(path, { method: 'PUT', headers: { 'Content-Type': 'application/json' }, body: JSON.stringify(body) });
}

export function getBoard(from: number, to: number, signal: AbortSignal): Promise<BoardResponse> {
  const period = new URLSearchParams({ from: new Date(from).toISOString(), to: new Date(to).toISOString() });
  return request(`/api/board?${period.toString()}`, { signal });
}

export function getSuggestion(callId: string, signal: AbortSignal): Promise<SuggestionResponse> {
  return request(`/api/calls/${encodeURIComponent(callId)}/suggestion`, { signal });
}

export function savePlan(callId: string, plan: PlanCallRequest): Promise<CallResponse> {
  return put(`/api/calls/${encodeURIComponent(callId)}/plan`, plan);
}

export function getDayPlan(): Promise<DayPlanResponse> {
  return request('/api/day-plan', {});
}

export function saveDayPlan(stays: DayPlanStay[]): Promise<unknown> {
  return put('/api/day-plan', { stays });
}
