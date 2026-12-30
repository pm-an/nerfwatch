import type { Call, Rules, Stay } from '../api/client';
import { MINUTE } from '../shared/time';
import type { Ship } from './layout';
import { rulesAt } from './tide';

function ship(kind: Ship['kind'], call: Call, berth: string, at: string, rules: Rules[]): Ship {
  const arrival = Date.parse(at);
  return {
    key: `${kind}-${call.id}`,
    kind,
    berth,
    vessel: call.vesselName,
    callId: call.id,
    arrival,
    departure: arrival + call.stayMinutes * MINUTE,
    transit: (rulesAt(rules, arrival)?.transitMinutes ?? 0) * MINUTE,
  };
}

export function plannedShips(calls: Call[], rules: Rules[]): Ship[] {
  return calls.flatMap((call) =>
    call.status === 'Planned' && call.plannedBerth !== null && call.plannedArrival !== null
      ? [ship('planned', call, call.plannedBerth, call.plannedArrival, rules)]
      : [],
  );
}

export function proposedShips(stays: Stay[], calls: Call[], rules: Rules[]): Ship[] {
  return stays.flatMap((stay) => {
    const call = calls.find((candidate) => candidate.id === stay.callId);
    return call ? [ship('proposed', call, stay.berth, stay.arrival, rules)] : [];
  });
}

export function suggestedShip(call: Call, berth: string, arrival: string, rules: Rules[]): Ship {
  return ship('suggested', call, berth, arrival, rules);
}
