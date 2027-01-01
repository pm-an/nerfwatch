import type { BoardResponse, DayPlanResponse, DayPlanStay } from '../api/schema';
import type { ChartStay } from '../chart/chartModel';

/** A proposal with what the board knows about its ships at that moment. */
export interface Proposal {
  sent: DayPlanStay[];
  /** In order of arrival. */
  stays: ChartStay[];
  leftOut: { id: string; vesselName: string }[];
}

export function describeProposal({ stays, leftOut }: DayPlanResponse, board: BoardResponse): Proposal {
  const calls = new Map(board.calls.map((call) => [call.id, call]));
  const find = (callId: string) => {
    const call = calls.get(callId);
    if (!call) {
      throw new Error('The harbour changed while the day was planned.');
    }
    return call;
  };
  return {
    sent: stays,
    stays: stays
      .map((stay) => {
        const { vesselName, stayMinutes } = find(stay.callId);
        return { callId: stay.callId, vesselName, berth: stay.berth, arrival: Date.parse(stay.arrival), minutes: stayMinutes, isProposed: true };
      })
      .toSorted((a, b) => a.arrival - b.arrival),
    leftOut: leftOut.map((id) => ({ id, vesselName: find(id).vesselName })),
  };
}
