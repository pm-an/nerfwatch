import type {
  BoardResponse,
  CallResponse,
  DayPlanResponse,
  PlanCallRequest,
  SaveDayPlanCommand,
  SaveDayPlanResponse,
  SuggestionResponse,
} from './schema';

/** A refusal by the API. Anything else that goes wrong stays an ordinary error. */
export class ApiError extends Error {
  constructor(
    readonly status: number,
    readonly violations: readonly string[],
  ) {
    super(`The API answered ${String(status)}.`);
  }
}

function violationsIn(problem: unknown): string[] {
  if (typeof problem !== 'object' || problem === null || !('violations' in problem) || !Array.isArray(problem.violations)) {
    return [];
  }

  return problem.violations.filter((code): code is string => typeof code === 'string');
}

async function request<T>(url: string, init?: RequestInit): Promise<T> {
  const response = await fetch(url, init);
  if (!response.ok) {
    const problem: unknown = await response.json().catch(() => null);
    throw new ApiError(response.status, violationsIn(problem));
  }

  return (await response.json()) as T;
}

function put<T>(url: string, body: unknown): Promise<T> {
  return request<T>(url, { method: 'PUT', headers: { 'Content-Type': 'application/json' }, body: JSON.stringify(body) });
}

export const api = {
  board: (from: string, to: string, signal: AbortSignal) =>
    request<BoardResponse>(`/api/board?${new URLSearchParams({ from, to }).toString()}`, { signal }),
  suggestion: (id: string, signal: AbortSignal) => request<SuggestionResponse>(`/api/calls/${id}/suggestion`, { signal }),
  plan: (id: string, body: PlanCallRequest) => put<CallResponse>(`/api/calls/${id}/plan`, body),
  dayPlan: () => request<DayPlanResponse>('/api/day-plan'),
  saveDayPlan: (body: SaveDayPlanCommand) => put<SaveDayPlanResponse>('/api/day-plan', body),
};
