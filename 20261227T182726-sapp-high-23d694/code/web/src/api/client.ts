import type { BoardResponse, CallResponse, DayPlanResponse, DayPlanStay, PlanCallRequest, SaveDayPlanResponse, SuggestionResponse } from './schema';

export class ApiError extends Error {
  readonly status: number;
  readonly violations: readonly string[];

  constructor(status: number, violations: readonly string[]) {
    super(`The API answered with ${status.toString()}.`);
    this.name = 'ApiError';
    this.status = status;
    this.violations = violations;
  }
}

const conflictStatus = 409;
const rulesBrokenStatus = 422;

export function isConflict(error: unknown): boolean {
  return error instanceof ApiError && error.status === conflictStatus;
}

/** Whether a refused save means that the harbour is not what the board shows, so that it must be loaded again. */
export function isOutdated(error: unknown): boolean {
  return isConflict(error) || (error instanceof ApiError && error.status === rulesBrokenStatus);
}

async function readViolations(response: Response): Promise<string[]> {
  const problem: unknown = await response.json().catch(() => null);
  if (typeof problem !== 'object' || problem === null || !('violations' in problem) || !Array.isArray(problem.violations)) {
    return [];
  }
  return problem.violations.filter((code) => typeof code === 'string');
}

async function send<T>(path: string, init: RequestInit): Promise<T> {
  const response = await fetch(path, init);
  if (!response.ok) {
    throw new ApiError(response.status, await readViolations(response));
  }
  return (await response.json()) as T;
}

function put<T>(path: string, body: unknown): Promise<T> {
  return send<T>(path, { method: 'PUT', headers: { 'Content-Type': 'application/json' }, body: JSON.stringify(body) });
}

export const api = {
  board: (from: string, to: string, signal: AbortSignal) =>
    send<BoardResponse>(`/api/board?${new URLSearchParams({ from, to }).toString()}`, { signal }),
  suggestion: (callId: string, signal: AbortSignal) => send<SuggestionResponse>(`/api/calls/${encodeURIComponent(callId)}/suggestion`, { signal }),
  plan: (callId: string, plan: PlanCallRequest) => put<CallResponse>(`/api/calls/${encodeURIComponent(callId)}/plan`, plan),
  proposeDayPlan: () => send<DayPlanResponse>('/api/day-plan', {}),
  saveDayPlan: (stays: readonly DayPlanStay[]) => put<SaveDayPlanResponse>('/api/day-plan', { stays }),
};
