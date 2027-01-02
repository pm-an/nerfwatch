import type { CallResponse, ClosureResponse, RulesResponse } from '../api/schema';
import { minute, overlaps, type Span } from '../shared/time';
import type { TimedItem } from './layout';
import { rulesAt } from './tide';

/** How sure a stay is: saved, part of a proposed day plan, or suggested for the chosen ship. */
export type StayKind = 'planned' | 'proposed' | 'suggested';

export interface Stay {
  call: CallResponse;
  berth: string;
  arrival: number;
  kind: StayKind;
}

export interface VisitItem extends TimedItem, Stay {}

export interface ClosureItem extends TimedItem {
  closure: ClosureResponse;
}

export const plannedStays = (calls: CallResponse[]): Stay[] =>
  calls.flatMap((call) =>
    call.status === 'Planned' && call.plannedBerth !== null && call.plannedArrival !== null
      ? [{ call, berth: call.plannedBerth, arrival: Date.parse(call.plannedArrival), kind: 'planned' }]
      : [],
  );

/** The visits that use the harbour in the period, each with its transits. */
export function visitsInView(stays: Stay[], rules: RulesResponse[], period: Span): VisitItem[] {
  return stays
    .map((stay) => {
      const departure = stay.arrival + stay.call.stayMinutes * minute;
      const transit = (rulesAt(rules, stay.arrival)?.transitMinutes ?? 0) * minute;
      return {
        ...stay,
        key: `${stay.kind}-${stay.call.id}`,
        name: stay.call.vesselName,
        stay: { from: stay.arrival, to: departure },
        whole: { from: stay.arrival - transit, to: departure + transit },
      };
    })
    .filter((visit) => overlaps(visit.whole, period));
}

export function closuresInView(closures: ClosureResponse[], period: Span): ClosureItem[] {
  return closures
    .map((closure) => {
      const span = { from: Date.parse(closure.from), to: Date.parse(closure.to) };
      return { key: closure.id, name: closure.reason, closure, stay: span, whole: span };
    })
    .filter((item) => overlaps(item.whole, period));
}
