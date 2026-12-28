import type {
  BoardResponse,
  CallResponse,
  DayPlanResponse,
  PlanCallRequest,
  SaveDayPlanCommand,
  SaveDayPlanResponse,
  SuggestionResponse,
} from './schema';

export class ApiError extends Error {
  constructor(
    readonly status: number,
    readonly violations: readonly string[],
  ) {
    super(`The API answered with ${String(status)}.`);
  }
}

export function fetchBoard(from: string, to: string) {
  return request<BoardResponse>(`/api/board?${new URLSearchParams({ from, to }).toString()}`);
}

export function fetchSuggestion(callId: string) {
  return request<SuggestionResponse>(`/api/calls/${callId}/suggestion`);
}

export function savePlan(callId: string, plan: PlanCallRequest) {
  return request<CallResponse>(`/api/calls/${callId}/plan`, plan);
}

export function fetchDayPlan() {
  return request<DayPlanResponse>('/api/day-plan');
}

export function saveDayPlan(plan: SaveDayPlanCommand) {
  return request<SaveDayPlanResponse>('/api/day-plan', plan);
}

/** Sends a GET, or a PUT when there is something to save. */
async function request<T>(address: string, body?: PlanCallRequest | SaveDayPlanCommand): Promise<T> {
  const response = await fetch(
    address,
    body && { method: 'PUT', headers: { 'Content-Type': 'application/json' }, body: JSON.stringify(body) },
  );
  if (!response.ok) {
    throw new ApiError(response.status, await readViolations(response));
  }
  return (await response.json()) as T;
}

async function readViolations(response: Response): Promise<string[]> {
  // A proxy or a server that is down answers with a body that is not a problem document.
  const problem: unknown = await response.json().catch(() => null);
  if (typeof problem !== 'object' || problem === null || !('violations' in problem) || !Array.isArray(problem.violations)) {
    return [];
  }
  return problem.violations.filter((code) => typeof code === 'string');
}
