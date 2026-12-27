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
    super(`The API answered ${String(status)}.`);
  }
}

async function violationsOf(response: Response): Promise<string[]> {
  const problem: unknown = await response.json().catch(() => null);
  if (typeof problem !== 'object' || problem === null || !('violations' in problem) || !Array.isArray(problem.violations)) {
    return [];
  }
  return problem.violations.filter((code): code is string => typeof code === 'string');
}

async function request<T>(path: string, method = 'GET', body?: unknown): Promise<T> {
  const response = await fetch(path, {
    method,
    ...(body === undefined ? {} : { headers: { 'Content-Type': 'application/json' }, body: JSON.stringify(body) }),
  });
  if (!response.ok) {
    throw new ApiError(response.status, await violationsOf(response));
  }
  return (await response.json()) as T;
}

export const getBoard = (from: string, to: string) =>
  request<BoardResponse>(`/api/board?${new URLSearchParams({ from, to }).toString()}`);

export const getSuggestion = (callId: string) =>
  request<SuggestionResponse>(`/api/calls/${encodeURIComponent(callId)}/suggestion`);

export const putPlan = (callId: string, plan: PlanCallRequest) =>
  request<CallResponse>(`/api/calls/${encodeURIComponent(callId)}/plan`, 'PUT', plan);

export const getDayPlan = () => request<DayPlanResponse>('/api/day-plan');

export const putDayPlan = (plan: SaveDayPlanCommand) => request<SaveDayPlanResponse>('/api/day-plan', 'PUT', plan);
