import type { Call, DayPlanStay, Rules, Slot } from '../api/client';
import { MINUTE } from '../shared/time';
import type { Period } from './period';
import { rulesAt } from './tide';

export interface Stay {
  callId: string;
  vessel: string;
  berth: string;
  arrival: number;
  departure: number;
  transit: number;
  isProposed: boolean;
}

function toStay(call: Call, slot: Slot, rules: Rules[], isProposed: boolean): Stay {
  const arrival = Date.parse(slot.arrival);
  return {
    callId: call.id,
    vessel: call.vesselName,
    berth: slot.berth,
    arrival,
    departure: arrival + call.stayMinutes * MINUTE,
    transit: (rulesAt(rules, arrival)?.transitMinutes ?? 0) * MINUTE,
    isProposed,
  };
}

export function plannedStays(calls: Call[], rules: Rules[]): Stay[] {
  return calls.flatMap((call) =>
    call.status === 'Planned' && call.plannedBerth !== null && call.plannedArrival !== null
      ? [toStay(call, { berth: call.plannedBerth, arrival: call.plannedArrival }, rules, false)]
      : [],
  );
}

export function proposedStays(stays: DayPlanStay[], calls: Call[], rules: Rules[]): Stay[] {
  return stays.flatMap((stay) => {
    const call = calls.find((candidate) => candidate.id === stay.callId);
    return call ? [toStay(call, stay, rules, true)] : [];
  });
}

export function overlaps(stay: Stay, period: Period): boolean {
  return stay.arrival - stay.transit < period.to && stay.departure + stay.transit > period.from;
}
