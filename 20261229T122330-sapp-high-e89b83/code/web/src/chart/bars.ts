import type { CallResponse, RulesResponse } from '../api/schema';
import { rulesAt } from '../tide/tide';
import { MINUTE } from '../time/time';

export interface Bar {
  callId: string;
  vessel: string;
  berth: string;
  arrival: number;
  departure: number;
  transit: number;
  isPreview: boolean;
}

interface Place {
  berth: string;
  arrival: string;
}

export function toBar(call: CallResponse, place: Place, rules: RulesResponse[], isPreview: boolean): Bar {
  const arrival = Date.parse(place.arrival);
  return {
    callId: call.id,
    vessel: call.vesselName,
    berth: place.berth,
    arrival,
    departure: arrival + call.stayMinutes * MINUTE,
    transit: (rulesAt(rules, arrival)?.transitMinutes ?? 0) * MINUTE,
    isPreview,
  };
}

export function plannedBars(calls: CallResponse[], rules: RulesResponse[]): Bar[] {
  return calls.flatMap((call) =>
    call.status === 'Planned' && call.plannedBerth !== null && call.plannedArrival !== null
      ? [toBar(call, { berth: call.plannedBerth, arrival: call.plannedArrival }, rules, false)]
      : [],
  );
}
