import type { BoardResponse, CallResponse, DayPlanResponse, DayPlanStay, PlanCallRequest, SaveDayPlanResponse, SuggestionResponse } from './schema';

const baseUrl = import.meta.env.VITE_API_URL ?? '';

/** An answer above 399, with the broken rules when the harbour refused a plan. */
export class ApiProblem extends Error {
  constructor(
    readonly status: number,
    readonly violations: string[],
  ) {
    super(`The API answered with ${status.toString()}.`);
  }
}

async function readViolations(response: Response): Promise<string[]> {
  const problem: unknown = await response.json().catch(() => null);
  const violations = typeof problem === 'object' && problem !== null && 'violations' in problem ? problem.violations : null;
  return Array.isArray(violations) ? violations.map(String) : [];
}

async function send(method: 'GET' | 'PUT', path: string, options: { body?: unknown; signal?: AbortSignal } = {}): Promise<unknown> {
  const response = await fetch(`${baseUrl}${path}`, {
    method,
    ...(options.signal ? { signal: options.signal } : {}),
    ...(options.body === undefined ? {} : { headers: { 'Content-Type': 'application/json' }, body: JSON.stringify(options.body) }),
  });
  if (!response.ok) {
    throw new ApiProblem(response.status, await readViolations(response));
  }

  return response.json();
}

export async function getBoard(from: string, to: string, signal: AbortSignal): Promise<BoardResponse> {
  return (await send('GET', `/api/board?${new URLSearchParams({ from, to }).toString()}`, { signal })) as BoardResponse;
}

export async function getSuggestion(callId: string, signal: AbortSignal): Promise<SuggestionResponse> {
  return (await send('GET', `/api/calls/${encodeURIComponent(callId)}/suggestion`, { signal })) as SuggestionResponse;
}

export async function planCall(callId: string, body: PlanCallRequest): Promise<CallResponse> {
  return (await send('PUT', `/api/calls/${encodeURIComponent(callId)}/plan`, { body })) as CallResponse;
}

export async function getDayPlan(): Promise<DayPlanResponse> {
  return (await send('GET', '/api/day-plan')) as DayPlanResponse;
}

export async function saveDayPlan(stays: DayPlanStay[]): Promise<SaveDayPlanResponse> {
  return (await send('PUT', '/api/day-plan', { body: { stays } })) as SaveDayPlanResponse;
}
