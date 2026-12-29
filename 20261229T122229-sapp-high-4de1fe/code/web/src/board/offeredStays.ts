import type { Call, Slot } from '../api/client';
import type { Stay } from '../chart/layout';
import { parseTime } from '../shared/time';

/** What the chart shows besides the plan: the suggestion for the chosen call and the proposal for the day. */
export function offeredStays(chosen: Call | undefined, slot: Slot | null | undefined, proposed: readonly Stay[]): Stay[] {
  if (!chosen || !slot) {
    return [...proposed];
  }
  const arrival = parseTime(slot.arrival) ?? 0;
  const isItsPlan =
    chosen.status === 'Planned' && chosen.plannedBerth === slot.berth && parseTime(chosen.plannedArrival ?? undefined) === arrival;
  return isItsPlan ? [...proposed] : [...proposed, { call: chosen, kind: 'suggested', berth: slot.berth, arrival }];
}
