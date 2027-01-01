import type { QueryClient } from '@tanstack/react-query';

/** Everything that a saved plan can change. */
export const harbourKey = ['harbour'] as const;
export const boardKey = (from: string) => [...harbourKey, 'board', from] as const;
export const suggestionKey = (callId: string, revision: number) => [...harbourKey, 'suggestion', callId, revision] as const;
export const openingKey = ['opening-period'] as const;
export const saveKey = ['save'] as const;

/** The board stays open all day, so it also picks up what other planners do. */
export const refreshInterval = 60_000;

export const reloadHarbour = (client: QueryClient) => client.invalidateQueries({ queryKey: harbourKey });
