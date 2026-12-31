import type { CallResponse } from '../api/schema';
import type { Stay } from './layout';

export function previewOf(call: CallResponse, slot: { berth: string; arrival: string }): Stay {
  return { ...describe(call), berth: slot.berth, arrival: new Date(slot.arrival), kind: 'preview' };
}

export function plannedStaysOf(calls: readonly CallResponse[]): Stay[] {
  return calls.flatMap((call) =>
    call.status === 'Planned' && call.plannedBerth !== null && call.plannedArrival !== null
      ? [{ ...describe(call), berth: call.plannedBerth, arrival: new Date(call.plannedArrival), kind: 'planned' as const }]
      : [],
  );
}

function describe(call: CallResponse) {
  return { callId: call.id, vesselName: call.vesselName, stayMinutes: call.stayMinutes };
}
