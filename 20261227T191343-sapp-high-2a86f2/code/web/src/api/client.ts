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
  readonly status: number;
  readonly violations: readonly string[];

  constructor(status: number, violations: readonly string[]) {
    super(`The API answered with status ${String(status)}.`);
    this.status = status;
    this.violations = violations;
  }
}

export const isStatus = (error: unknown, ...statuses: number[]): error is ApiError =>
  error instanceof ApiError && statuses.includes(error.status);

async function readViolations(response: Response): Promise<string[]> {
  const problem: unknown = await response.json().catch(() => null);
  const isListed = typeof problem === 'object' && problem !== null && 'violations' in problem && Array.isArray(problem.violations);
  return isListed ? (problem.violations as unknown[]).filter((code) => typeof code === 'string') : [];
}

async function request<T>(path: string, init: RequestInit): Promise<T> {
  const response = await fetch(path, init);
  if (!response.ok) {
    throw new ApiError(response.status, await readViolations(response));
  }
  return (await response.json()) as T;
}

const put = <T>(path: string, body: unknown): Promise<T> =>
  request(path, { method: 'PUT', headers: { 'Content-Type': 'application/json' }, body: JSON.stringify(body) });

const callPath = (id: string, part: string) => `/api/calls/${encodeURIComponent(id)}/${part}`;

export const api = {
  board: (from: string, to: string, signal: AbortSignal) =>
    request<BoardResponse>(`/api/board?${new URLSearchParams({ from, to }).toString()}`, { signal }),
  suggestion: (id: string, signal: AbortSignal) => request<SuggestionResponse>(callPath(id, 'suggestion'), { signal }),
  planCall: (id: string, plan: PlanCallRequest) => put<CallResponse>(callPath(id, 'plan'), plan),
  proposeDay: () => request<DayPlanResponse>('/api/day-plan', {}),
  saveDay: (plan: SaveDayPlanCommand) => put<SaveDayPlanResponse>('/api/day-plan', plan),
};
