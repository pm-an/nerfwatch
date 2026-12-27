import type {
  BoardResponse,
  CallResponse,
  DayPlanResponse,
  PlanCallRequest,
  SaveDayPlanCommand,
  SaveDayPlanResponse,
  SuggestionResponse,
} from './schema';

/** Empty when the board and the API share an address, as they do behind the development server. */
const baseUrl: string = import.meta.env.VITE_API_URL ?? '';

export class ApiError extends Error {
  constructor(
    readonly status: number,
    readonly violations: readonly string[],
  ) {
    super(`The API answered with ${String(status)}.`);
  }
}

export function isConflict(error: Error | null): boolean {
  return error instanceof ApiError && error.status === 409;
}

function violationsIn(problem: unknown): string[] {
  if (typeof problem !== 'object' || problem === null || !('violations' in problem) || !Array.isArray(problem.violations)) {
    return [];
  }
  return problem.violations.filter((code) => typeof code === 'string');
}

async function readProblem(response: Response): Promise<unknown> {
  try {
    return await response.json();
  } catch {
    // A proxy in between may answer without a problem document. The status then says enough.
    return null;
  }
}

async function send(path: string, init: RequestInit = {}): Promise<unknown> {
  const response = await fetch(`${baseUrl}${path}`, init);
  if (!response.ok) {
    throw new ApiError(response.status, violationsIn(await readProblem(response)));
  }
  return response.json();
}

function put(path: string, body: unknown): Promise<unknown> {
  return send(path, { method: 'PUT', headers: { 'Content-Type': 'application/json' }, body: JSON.stringify(body) });
}

export const harbourApi = {
  board: (from: string, to: string) => send(`/api/board?${new URLSearchParams({ from, to }).toString()}`) as Promise<BoardResponse>,
  suggestion: (callId: string) => send(`/api/calls/${encodeURIComponent(callId)}/suggestion`) as Promise<SuggestionResponse>,
  planCall: (callId: string, plan: PlanCallRequest) =>
    put(`/api/calls/${encodeURIComponent(callId)}/plan`, plan) as Promise<CallResponse>,
  proposeDayPlan: () => send('/api/day-plan') as Promise<DayPlanResponse>,
  saveDayPlan: (plan: SaveDayPlanCommand) => put('/api/day-plan', plan) as Promise<SaveDayPlanResponse>,
};
