import type { BoardResponse, CallResponse, DayPlanResponse, PlanCallRequest, SaveDayPlanCommand, SaveDayPlanResponse, SuggestionResponse } from './schema';

const CONFLICT = 409;
const BROKEN_RULES = 422;

interface Problem {
  violations?: string[];
}

export class ApiError extends Error {
  readonly status: number;
  readonly violations: string[];

  constructor(status: number, violations: string[]) {
    super(`The API answered with ${String(status)}.`);
    this.status = status;
    this.violations = violations;
  }
}

export function isConflict(error: unknown): boolean {
  return error instanceof ApiError && error.status === CONFLICT;
}

export function brokenRules(error: unknown): string[] {
  return error instanceof ApiError && error.status === BROKEN_RULES ? error.violations : [];
}

export function isBrokenRules(error: unknown): boolean {
  return error instanceof ApiError && error.status === BROKEN_RULES;
}

async function readProblem(response: Response): Promise<Problem> {
  try {
    return (await response.json()) as Problem;
  } catch {
    // A proxy in between can answer with a page of its own; the status says enough then.
    return {};
  }
}

async function request<T>(address: string, init?: RequestInit): Promise<T> {
  const response = await fetch(address, init);
  if (!response.ok) {
    throw new ApiError(response.status, (await readProblem(response)).violations ?? []);
  }
  return (await response.json()) as T;
}

function put<T>(address: string, body: unknown): Promise<T> {
  return request<T>(address, { method: 'PUT', headers: { 'Content-Type': 'application/json' }, body: JSON.stringify(body) });
}

export function getBoard(from: string, to: string, signal: AbortSignal): Promise<BoardResponse> {
  return request(`/api/board?${new URLSearchParams({ from, to }).toString()}`, { signal });
}

export function getSuggestion(callId: string, signal: AbortSignal): Promise<SuggestionResponse> {
  return request(`/api/calls/${encodeURIComponent(callId)}/suggestion`, { signal });
}

export function savePlan(callId: string, plan: PlanCallRequest): Promise<CallResponse> {
  return put(`/api/calls/${encodeURIComponent(callId)}/plan`, plan);
}

export function getDayPlan(): Promise<DayPlanResponse> {
  return request('/api/day-plan');
}

export function saveDayPlan(plan: SaveDayPlanCommand): Promise<SaveDayPlanResponse> {
  return put('/api/day-plan', plan);
}
