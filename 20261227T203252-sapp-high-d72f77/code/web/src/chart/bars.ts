import type { Board, Call, Slot } from '../api/client';
import type { ProposedStay } from '../dayPlan/useDayPlanBehavior';
import { minute } from '../time';
import type { Bar } from './layout';
import { transitLength } from './water';

interface Stay {
  callId: string;
  name: string;
  berth: string;
  arrival: string;
  stayMinutes: number;
  kind: Bar['kind'];
}

const toBar = (board: Board, stay: Stay): Bar => {
  const arrival = Date.parse(stay.arrival);
  return {
    key: `${stay.kind}-${stay.callId}`,
    callId: stay.callId,
    name: stay.name,
    berth: stay.berth,
    arrival,
    departure: arrival + stay.stayMinutes * minute,
    transit: transitLength(board.rules, arrival),
    kind: stay.kind,
  };
};

const described = (call: Call) => ({ callId: call.id, name: call.vesselName, stayMinutes: call.stayMinutes });

/** Everything that is drawn as a ship at a berth: saved stays, the suggested slot and the proposed day plan. */
export const toBars = (board: Board, suggestion: { call: Call; slot: Slot } | undefined, proposed: readonly ProposedStay[]): Bar[] => [
  ...board.calls.flatMap((call) =>
    call.status === 'Planned' && call.plannedBerth && call.plannedArrival
      ? [toBar(board, { ...described(call), berth: call.plannedBerth, arrival: call.plannedArrival, kind: 'planned' })]
      : [],
  ),
  ...(suggestion ? [toBar(board, { ...described(suggestion.call), ...suggestion.slot, kind: 'suggestion' })] : []),
  ...proposed.map((stay) => toBar(board, { ...stay, name: stay.vessel, kind: 'proposal' })),
];
