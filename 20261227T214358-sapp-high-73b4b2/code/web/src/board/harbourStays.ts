import type { Call, Slot } from '../api/harbour';
import { plannedStays, type Stay } from '../chart/lanes';
import type { Proposal } from '../dayPlan/proposal';

/** The suggested slot of the chosen call, when it differs from the plan the call already has. */
function preview(call: Call, slot: Slot): Stay[] {
  const arrival = Date.parse(slot.arrival);
  const unchanged =
    call.status === 'Planned' && call.plannedBerth === slot.berth && Date.parse(call.plannedArrival ?? '') === arrival;
  return unchanged
    ? []
    : [{ callId: call.id, vessel: call.vesselName, berth: slot.berth, arrival, minutes: call.stayMinutes, proposed: true }];
}

/** Planned stays, and what is proposed: the day plan when one is open, else the chosen call's suggestion. */
export function harbourStays(
  calls: readonly Call[],
  proposal: Proposal | undefined,
  chosen: { call: Call; slot: Slot } | undefined,
): Stay[] {
  const planned = plannedStays(calls);
  if (proposal) {
    return [
      ...planned,
      ...proposal.stays.map(({ stay, vessel, minutes }) => ({
        callId: stay.callId,
        vessel,
        berth: stay.berth,
        arrival: Date.parse(stay.arrival),
        minutes,
        proposed: true,
      })),
    ];
  }

  return chosen ? [...planned, ...preview(chosen.call, chosen.slot)] : planned;
}
