import { useQuery } from '@tanstack/react-query';
import { suggestionQuery } from '../api/queries';
import type { BoardResponse, CallResponse, DayPlanResponse, SlotResponse } from '../api/schema';
import { findPassages, nextHighWater, sampleTide, toWaters } from '../tide/tide';
import type { Period } from '../time/period';
import { plannedBars, toBar, type Bar } from './bars';
import { layoutRows } from './layout';
import { layoutTicks } from './ticks';
import { drawTide } from './tideDrawing';

export interface ChartInput {
  board: BoardResponse;
  period: Period;
  now: number;
  chosenCall: CallResponse | undefined;
  proposal: DayPlanResponse | undefined;
}

/** A plan of the whole day takes the place of the suggestion for one ship. */
function previewBars({ board, chosenCall, proposal }: ChartInput, slot: SlotResponse | undefined): Bar[] {
  if (proposal) {
    return proposal.stays.flatMap((stay) => {
      const call = board.calls.find(({ id }) => id === stay.callId);
      return call ? [toBar(call, stay, board.rules, true)] : [];
    });
  }
  if (!chosenCall || !slot) {
    return [];
  }
  const isPresentPlan = chosenCall.status === 'Planned' && chosenCall.plannedBerth === slot.berth && chosenCall.plannedArrival === slot.arrival;
  return isPresentPlan ? [] : [toBar(chosenCall, slot, board.rules, true)];
}

export function useChartBehavior(input: ChartInput) {
  const { board, period, now, chosenCall } = input;
  const { start, end } = period;
  const suggestion = useQuery({ ...suggestionQuery(chosenCall?.id ?? ''), enabled: chosenCall !== undefined });

  const share = (at: number) => (Math.min(Math.max(at, start), end) - start) / (end - start);
  const waters = toWaters(board.tides);
  const samples = sampleTide(waters, start, end);
  const isNowInView = now >= start && now < end;
  const bars = [...plannedBars(board.calls, board.rules), ...previewBars(input, suggestion.data?.slot ?? undefined)];

  return {
    rows: layoutRows(board.berths, bars, start, end),
    ticks: layoutTicks(start, end),
    tide: drawTide(waters, samples, share),
    nextHighWater: nextHighWater(waters, isNowInView ? now : start),
    passages: chosenCall ? findPassages(samples, board.rules, chosenCall.draught).map(({ from, to }) => ({ left: share(from), width: share(to) - share(from) })) : [],
    closures: board.closures.map(({ id, reason, from, to }) => {
      const [closedFrom, closedTo] = [Date.parse(from), Date.parse(to)];
      return { id, reason, from: closedFrom, to: closedTo, left: share(closedFrom), width: share(closedTo) - share(closedFrom) };
    }),
    now: isNowInView ? share(now) : undefined,
  };
}

export type ChartBehavior = ReturnType<typeof useChartBehavior>;
