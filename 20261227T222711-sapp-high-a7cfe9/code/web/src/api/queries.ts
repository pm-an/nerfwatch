import { useIsMutating, type QueryClient } from '@tanstack/react-query';
import { getBoard, type Board, type Call } from './client';

export const HOUR = 3_600_000;
export const PERIOD = 48 * HOUR;

/** Every mutation that saves a plan carries this key, so that only one of them runs at a time. */
export const SAVE_KEY = ['save'];

export function boardQuery(from: number) {
  return { queryKey: ['board', from], queryFn: () => getBoard(from, from + PERIOD) };
}

export function useSaving(): boolean {
  return useIsMutating({ mutationKey: SAVE_KEY }) > 0;
}

/** Puts saved calls on every loaded board at once, then loads the boards again. */
export async function refreshAfterSaving(client: QueryClient, saved: readonly Call[] = []): Promise<void> {
  const latest = new Map(saved.map((call) => [call.id, call]));
  client.setQueriesData<Board>({ queryKey: ['board'] }, (board) =>
    board ? { ...board, calls: board.calls.map((call) => latest.get(call.id) ?? call) } : board,
  );
  await Promise.all([
    client.invalidateQueries({ queryKey: ['board'] }),
    client.invalidateQueries({ queryKey: ['suggestion'] }),
  ]);
}
