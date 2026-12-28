import type { BoardResponse, CallResponse, SlotResponse } from '../api/schema';
import type { ProposedStay } from '../dayPlan/useDayPlanBehavior';
import { rulesAt } from '../harbour/tide';
import { MINUTE } from '../harbour/time';
import type { ChartStay, StayKind } from './layout';

interface Visit {
  callId: string;
  vessel: string;
  berth: string;
  arrival: string;
  stayMinutes: number;
}

/** Everything to draw in the berth rows: what is planned, what is proposed and what is suggested. */
export function chartStays(
  board: BoardResponse,
  proposed: readonly ProposedStay[],
  suggested: { call: CallResponse; slot: SlotResponse } | undefined,
): ChartStay[] {
  const toStay = (kind: StayKind, visit: Visit): ChartStay => {
    const arrival = Date.parse(visit.arrival);
    return {
      kind,
      callId: visit.callId,
      vessel: visit.vessel,
      berth: visit.berth,
      arrival,
      departure: arrival + visit.stayMinutes * MINUTE,
      transit: (rulesAt(board.rules, arrival)?.transitMinutes ?? 0) * MINUTE,
    };
  };
  const planned = board.calls.flatMap((call) =>
    call.status === 'Planned' && call.plannedBerth !== null && call.plannedArrival !== null
      ? [toStay('planned', { ...call, callId: call.id, vessel: call.vesselName, berth: call.plannedBerth, arrival: call.plannedArrival })]
      : [],
  );
  const suggestion = suggested
    ? [toStay('suggested', { ...suggested.call, ...suggested.slot, callId: suggested.call.id, vessel: suggested.call.vesselName })]
    : [];

  return [...planned, ...proposed.map((stay) => toStay('proposed', stay)), ...suggestion];
}
