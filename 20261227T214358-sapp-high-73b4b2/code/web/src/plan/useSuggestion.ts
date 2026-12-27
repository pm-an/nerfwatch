import { skipToken, useQuery } from '@tanstack/react-query';
import { getSuggestion, type Call } from '../api/harbour';

export const useSuggestion = (call: Call | undefined) =>
  useQuery({
    queryKey: ['suggestion', call?.id, call?.revision],
    queryFn: call === undefined ? skipToken : () => getSuggestion(call.id),
    refetchInterval: 30_000,
  });
