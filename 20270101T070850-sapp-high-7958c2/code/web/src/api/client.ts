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
    super(`The API answered with ${status.toString()}`);
  }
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

const put = <T>(path: string, body: unknown) =>
  send<T>(path, { method: 'PUT', headers: { 'Content-Type': 'application/json' }, body: JSON.stringify(body) });

export const getBoard = (from: string, to: string, signal: AbortSignal) =>
  send<BoardResponse>(`/api/board?${new URLSearchParams({ from, to }).toString()}`, { signal });

export const getSuggestion = (callId: string, signal: AbortSignal) =>
  send<SuggestionResponse>(`/api/calls/${callId}/suggestion`, { signal });

export const planCall = (callId: string, plan: PlanCallRequest) => put<CallResponse>(`/api/calls/${callId}/plan`, plan);

export const getDayPlan = () => send<DayPlanResponse>('/api/day-plan', {});

export const saveDayPlan = (plan: SaveDayPlanCommand) => put<SaveDayPlanResponse>('/api/day-plan', plan);
