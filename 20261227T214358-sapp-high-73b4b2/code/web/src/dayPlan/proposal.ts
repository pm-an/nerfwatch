import type { Call, DayPlan, DayPlanStay } from '../api/harbour';

export interface ProposedStay {
  stay: DayPlanStay;
  vessel: string;
  minutes: number;
}

export interface Proposal {
  /** In order of arrival. */
  stays: ProposedStay[];
  leftOut: { callId: string; vessel: string }[];
}

/** Gives every ship of a day plan its name, from a board loaded after the plan was made. */
export function toProposal(plan: DayPlan, calls: readonly Call[]): Proposal {
  const byId = new Map(calls.map((call) => [call.id, call]));
  const callOf = (id: string) => {
    const call = byId.get(id);
    if (call === undefined) {
      throw new Error(`The board does not know the call ${id}.`);
    }

    return call;
  };

  return {
    stays: plan.stays
      .map((stay) => ({ stay, vessel: callOf(stay.callId).vesselName, minutes: callOf(stay.callId).stayMinutes }))
      .sort((one, other) => Date.parse(one.stay.arrival) - Date.parse(other.stay.arrival)),
    leftOut: plan.leftOut.map((callId) => ({ callId, vessel: callOf(callId).vesselName })),
  };
}
