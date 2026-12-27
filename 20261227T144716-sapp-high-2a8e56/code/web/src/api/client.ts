import type {
  BoardResponse,
  CallResponse,
  DayPlanResponse,
  PlanCallRequest,
  SaveDayPlanCommand,
  SaveDayPlanResponse,
  SuggestionResponse,
} from './schema';

interface Problem {
  violations?: string[];
}

/** An answer of the API that is not a success. */
export class ApiError extends Error {
  readonly status: number;
  readonly violations: string[];

  constructor(status: number, violations: string[]) {
    super(`The API answered ${String(status)}.`);
    this.status = status;
    this.violations = violations;
  }
}

async function readViolations(response: Response): Promise<string[]> {
  try {
    const problem = (await response.json()) as Problem | null;
    return problem?.violations ?? [];
  } catch {
    // A proxy in between may answer with a page instead of a problem document. The status still says enough.
    return [];
  }
}

async function request<T>(path: string, init?: RequestInit): Promise<T> {
  const response = await fetch(path, init);
  if (!response.ok) {
    throw new ApiError(response.status, await readViolations(response));
  }

  return (await response.json()) as T;
}

function put<T>(path: string, body: unknown): Promise<T> {
  return request<T>(path, { method: 'PUT', headers: { 'Content-Type': 'application/json' }, body: JSON.stringify(body) });
}

export function getBoard(from: string, to: string, signal: AbortSignal): Promise<BoardResponse> {
  return request<BoardResponse>(`/api/board?${new URLSearchParams({ from, to }).toString()}`, { signal });
}

export function getSuggestion(callId: string, signal: AbortSignal): Promise<SuggestionResponse> {
  return request<SuggestionResponse>(`/api/calls/${callId}/suggestion`, { signal });
}

export function planCall(callId: string, plan: PlanCallRequest): Promise<CallResponse> {
  return put<CallResponse>(`/api/calls/${callId}/plan`, plan);
}

export function getDayPlan(): Promise<DayPlanResponse> {
  return request<DayPlanResponse>('/api/day-plan');
}

export function saveDayPlan(plan: SaveDayPlanCommand): Promise<SaveDayPlanResponse> {
  return put<SaveDayPlanResponse>('/api/day-plan', plan);
}
