import type { QueryClient } from '@tanstack/react-query';
import { api, type Board, type Stay } from '../api/client';
import { boardQuery, loadBoard } from '../api/queries';

export interface ProposedStay extends Stay {
  vessel: string;
  stayMinutes: number;
}

export interface Proposal {
  stays: ProposedStay[];
  leftOut: { id: string; vessel: string }[];
}

function callIn(board: Board, id: string) {
  const call = board.calls.find((found) => found.id === id);
  if (!call) {
    throw new Error('The proposal names a call that is not on the board.');
  }

  return call;
}

/** Asks for a day plan and loads the board again, so that every ship in it has a name. */
export async function requestProposal(client: QueryClient, from: number): Promise<Proposal> {
  const plan = await api.dayPlan();
  // Loaded outside the cache, so that a failure is reported as the day plan's and not the board's.
  const board = await loadBoard(from);
  client.setQueryData(boardQuery(from).queryKey, board);
  return {
    stays: plan.stays
      .map((stay) => {
        const call = callIn(board, stay.callId);
        return { ...stay, vessel: call.vesselName, stayMinutes: call.stayMinutes };
      })
      .sort((a, b) => Date.parse(a.arrival) - Date.parse(b.arrival)),
    leftOut: plan.leftOut.map((id) => ({ id, vessel: callIn(board, id).vesselName })),
  };
}
