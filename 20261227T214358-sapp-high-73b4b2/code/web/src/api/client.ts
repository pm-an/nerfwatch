/** An answer above 399, with the broken rules when the harbour refused a plan. */
export class ApiError extends Error {
  constructor(
    readonly status: number,
    readonly violations: readonly string[],
  ) {
    super(`The API answered ${String(status)}.`);
  }
}

async function violationsOf(response: Response): Promise<string[]> {
  try {
    const problem = (await response.json()) as { violations?: string[] };
    return problem.violations ?? [];
  } catch {
    // A gateway may answer with a page instead of a problem document; the status still tells what happened.
    return [];
  }
}

export async function request<T>(path: string, method = 'GET', body?: unknown): Promise<T> {
  const response = await fetch(path, {
    method,
    ...(body === undefined ? {} : { headers: { 'Content-Type': 'application/json' }, body: JSON.stringify(body) }),
  });
  if (!response.ok) {
    throw new ApiError(response.status, await violationsOf(response));
  }

  return (await response.json()) as T;
}
