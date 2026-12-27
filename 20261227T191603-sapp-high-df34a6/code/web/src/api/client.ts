import type {
  BoardResponse,
  CallResponse,
  DayPlanResponse,
  PlanCallRequest,
  SaveDayPlanCommand,
  SaveDayPlanResponse,
  SuggestionResponse,
} from './schema';

/** An answer above 399. Only a plan that breaks rules has violations. */
export class ApiError extends Error {
  constructor(
    readonly status: number,
    readonly violations: readonly string[],
  ) {
    super(`The API answered with ${String(status)}.`);
  }
}

function readViolations(problem: unknown): string[] {
  if (typeof problem !== 'object' || problem === null || !('violations' in problem) || !Array.isArray(problem.violations)) {
    return [];
  }
  return problem.violations.filter((code): code is string => typeof code === 'string');
}

async function send<T>(address: string, options: RequestInit = {}): Promise<T> {
  const response = await fetch(address, options);
  if (!response.ok) {
    const problem: unknown = await response.json().catch(() => null);
    throw new ApiError(response.status, readViolations(problem));
  }
  return (await response.json()) as T;
}

function put<T>(address: string, body: unknown): Promise<T> {
  return send(address, { method: 'PUT', headers: { 'Content-Type': 'application/json' }, body: JSON.stringify(body) });
}

function callAddress(callId: string, action: string): string {
  return `/api/calls/${encodeURIComponent(callId)}/${action}`;
}

export const api = {
  board: (from: string, to: string, signal: AbortSignal) =>
    send<BoardResponse>(`/api/board?${new URLSearchParams({ from, to }).toString()}`, { signal }),
  suggestion: (callId: string, signal: AbortSignal) =>
    send<SuggestionResponse>(callAddress(callId, 'suggestion'), { signal }),
  plan: (callId: string, plan: PlanCallRequest) => put<CallResponse>(callAddress(callId, 'plan'), plan),
  proposeDayPlan: () => send<DayPlanResponse>('/api/day-plan'),
  saveDayPlan: (plan: SaveDayPlanCommand) => put<SaveDayPlanResponse>('/api/day-plan', plan),
};
