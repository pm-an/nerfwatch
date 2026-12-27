import type { QueryClient } from '@tanstack/react-query';
import { periodFrom } from '../time';
import { getBoard } from './client';

export const queryKeys = {
  board: ['board'] as const,
  suggestion: ['suggestion'] as const,
  /** Shared by every mutation that saves a plan, so that only one runs at a time. */
  save: ['save'] as const,
};

export const boardQuery = (start: number) => {
  const period = periodFrom(start);
  return {
    queryKey: [...queryKeys.board, start],
    queryFn: () => getBoard(new Date(period.from).toISOString(), new Date(period.to).toISOString()),
  };
};

export const refreshHarbour = async (client: QueryClient) => {
  await Promise.all([
    client.invalidateQueries({ queryKey: queryKeys.board }),
    client.invalidateQueries({ queryKey: queryKeys.suggestion }),
  ]);
};

export const isSaving = (client: QueryClient) => client.isMutating({ mutationKey: queryKeys.save }) > 0;
