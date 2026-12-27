import type { BoardResponse, CallResponse, DayPlanResponse, DayPlanStay, PlanCallRequest, SaveDayPlanResponse, SuggestionResponse } from './schema';

const statusCodes = { conflict: 409, rulesBroken: 422 };

export class ApiError extends Error {
  constructor(
    readonly status: number,
    readonly violations: string[],
  ) {
    super(`The API answered with status ${String(status)}.`);
  }

  get isConflict() {
    return this.status === statusCodes.conflict;
  }

  get breaksRules() {
    return this.status === statusCodes.rulesBroken;
  }
}

/** Whether a save was refused because the harbour is no longer what the planner saw. */
export function meansHarbourChanged(error: unknown): boolean {
  return error instanceof ApiError && (error.isConflict || error.breaksRules);
}

function violationsIn(problem: unknown): string[] {
  if (typeof problem !== 'object' || problem === null || !('violations' in problem) || !Array.isArray(problem.violations)) {
    return [];
  }
  return problem.violations.filter((code) => typeof code === 'string');
}

async function request<T>(path: string, init?: RequestInit): Promise<T> {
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

export const api = {
  board: (from: string, to: string) => request<BoardResponse>(`/api/board?${new URLSearchParams({ from, to }).toString()}`),
  suggestion: (callId: string) => request<SuggestionResponse>(`/api/calls/${callId}/suggestion`),
  plan: (callId: string, plan: PlanCallRequest) => put<CallResponse>(`/api/calls/${callId}/plan`, plan),
  proposeDay: () => request<DayPlanResponse>('/api/day-plan'),
  saveDay: (stays: DayPlanStay[]) => put<SaveDayPlanResponse>('/api/day-plan', { stays }),
};
