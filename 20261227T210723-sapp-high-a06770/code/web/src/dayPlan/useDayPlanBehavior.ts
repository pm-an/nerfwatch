import { useMutation, useQuery, useQueryClient, type QueryClient } from '@tanstack/react-query';
import { ApiError, getDayPlan, putDayPlan } from '../api/client';
import { isSaving, refreshHarbour, SAVE_KEY, useSaving } from '../api/queries';
import type { BoardResponse, DayPlanStay } from '../api/schema';
import { needsPlan } from '../board/useBoardBehavior';
import { formatTime } from '../time';

const DAY_PLAN_KEY = ['dayPlan'];

const harbourChanged = (error: Error | null) => error instanceof ApiError && (error.status === 409 || error.status === 422);

const discardProposal = (client: QueryClient) => client.resetQueries({ queryKey: DAY_PLAN_KEY });

/** The proposal is asked for only on demand, and stays in the cache when asking again fails. */
function useProposal() {
  const client = useQueryClient();
  return useQuery({
    queryKey: DAY_PLAN_KEY,
    enabled: false,
    queryFn: async () => {
      const proposal = await getDayPlan();
      // Every ship in the proposal needs a name from the board.
      await client.refetchQueries({ queryKey: ['board'], type: 'active' }, { throwOnError: true });
      return proposal;
    },
  });
}

function useAccept() {
  const client = useQueryClient();
  return useMutation({
    mutationKey: SAVE_KEY,
    mutationFn: (stays: DayPlanStay[]) => putDayPlan({ stays }),
    onSuccess: async () => {
      await refreshHarbour(client);
      await discardProposal(client);
    },
    onError: async (error) => {
      if (harbourChanged(error)) {
        await discardProposal(client);
        await refreshHarbour(client);
      }
    },
  });
}

export function useDayPlanBehavior(board: BoardResponse | undefined, names: ReadonlyMap<string, string>) {
  const client = useQueryClient();
  const proposal = useProposal();
  const accept = useAccept();
  const { data } = proposal;
  const nameOf = (callId: string) => names.get(callId) ?? '';
  const changed = harbourChanged(accept.error);

  return {
    canPlan: board?.calls.some(needsPlan) ?? false,
    planning: proposal.isFetching,
    saving: useSaving(),
    changed,
    failed: !proposal.isFetching && (proposal.isError || (accept.isError && !changed)),
    stays: data?.stays ?? [],
    proposal: data && {
      stays: [...data.stays]
        .sort((a, b) => Date.parse(a.arrival) - Date.parse(b.arrival))
        .map((stay) => ({
          callId: stay.callId,
          vessel: nameOf(stay.callId),
          berth: stay.berth,
          arrival: formatTime(Date.parse(stay.arrival)),
        })),
      leftOut: data.leftOut.map((callId) => ({ callId, vessel: nameOf(callId) })),
    },
    plan: () => {
      accept.reset();
      void proposal.refetch();
    },
    accept: () => {
      if (data && !isSaving(client)) {
        accept.mutate(data.stays);
      }
    },
    discard: () => {
      accept.reset();
      void discardProposal(client);
    },
  };
}

export type DayPlanModel = ReturnType<typeof useDayPlanBehavior>;
