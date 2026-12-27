import { useQuery } from '@tanstack/react-query';
import { getSuggestion, type Call } from '../api/client';
import { queryKeys } from '../api/queries';

export const useSuggestion = (call: Call | undefined) =>
  useQuery({
    queryKey: [...queryKeys.suggestion, call?.id, call?.revision],
    queryFn: () => getSuggestion(call?.id ?? ''),
    enabled: call !== undefined,
  });
