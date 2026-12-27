import { useCallback, useState } from 'react';
import type { BoardResponse, CallResponse, SlotResponse } from '../api/schema';
import type { Period } from '../board/period';
import type { ProposedStay } from '../dayPlan/useDayPlanBehavior';
import { day, hour, minute } from '../shared/time';
import { laneCount, placeStays, spanOf, timelineWidth, type Stay } from './layout';
import { measureName } from './measureText';
import { neededTide, nextHighWater, passableWindows, rulesAt, sampleTide, transitLength } from './tide';

interface ChartInput {
  period: Period;
  board: BoardResponse;
  call: CallResponse | undefined;
  slot: SlotResponse | null | undefined;
  proposedStays: ProposedStay[] | undefined;
}

const hoursPerTick = 6;
/** Room in pixels for the height and time of one high or low water. */
export const turnWidth = 60;

function toStay(board: BoardResponse, call: CallResponse, berth: string, arrivesAt: string, isProposal: boolean): Stay {
  const arrival = Date.parse(arrivesAt);
  const departure = arrival + call.stayMinutes * minute;
  return { id: call.id, vessel: call.vesselName, berth, arrival, departure, transit: transitLength(board.rules, arrival), isProposal };
}

/** The planned stays with the proposed day plan or, without one, the suggestion for the chosen call. */
function staysToDraw({ board, call, slot, proposedStays }: ChartInput): Stay[] {
  const planned = board.calls.flatMap((other) =>
    other.status === 'Planned' && other.plannedBerth !== null && other.plannedArrival !== null
      ? [toStay(board, other, other.plannedBerth, other.plannedArrival, false)]
      : [],
  );
  if (proposedStays) {
    return [...planned, ...proposedStays.flatMap((stay) => (stay.call ? [toStay(board, stay.call, stay.berth, stay.arrival, true)] : []))];
  }
  const isPlannedThere = call?.status === 'Planned' && slot?.berth === call.plannedBerth && slot.arrival === call.plannedArrival;
  return call && slot && !isPlannedThere ? [...planned, toStay(board, call, slot.berth, slot.arrival, true)] : planned;
}

function ticksIn(period: Period, width: number) {
  const step = hoursPerTick * hour;
  const ticks = [];
  for (let time = Math.ceil(period.from / step) * step; time < period.to; time += step) {
    ticks.push({ time, left: spanOf(period, width, period.from, time).width, startsDay: time % day === 0 || ticks.length === 0 });
  }
  return ticks;
}

/** The high and low waters to write down: kept inside the drawing and off each other. */
function turnsIn(board: BoardResponse, period: Period, width: number) {
  const turns: { at: string; height: number; centre: number; isHigh: boolean }[] = [];
  for (const [index, { at, height }] of board.tides.entries()) {
    const time = Date.parse(at);
    const centre = Math.min(width - turnWidth / 2, Math.max(turnWidth / 2, spanOf(period, width, period.from, time).width));
    const previous = turns.at(-1);
    if (time >= period.from && time <= period.to && (!previous || centre - previous.centre >= turnWidth)) {
      const neighbour = board.tides[index + 1] ?? board.tides[index - 1];
      turns.push({ at, height, centre, isHigh: height > (neighbour?.height ?? 0) });
    }
  }
  return turns;
}

/** Both transits of every stay, for the one channel they share. */
function transitsIn(stays: Stay[], period: Period, width: number) {
  return stays
    .flatMap((stay) => [
      { stay, side: 'in', from: stay.arrival - stay.transit, to: stay.arrival },
      { stay, side: 'out', from: stay.departure, to: stay.departure + stay.transit },
    ])
    .map(({ stay, side, from, to }) => ({
      key: `${stay.id}-${side}-${String(stay.isProposal)}`,
      isProposal: stay.isProposal,
      ...spanOf(period, width, from, to),
    }))
    .filter((transit) => transit.width > 0);
}

/** The tide over the period and, for a chosen ship, the tide it needs and when there is enough. */
function waterIn({ board, period, call }: ChartInput, width: number) {
  const tide = sampleTide(board.tides, period);
  const leftOf = (time: number) => spanOf(period, width, period.from, time).width;
  const now = Date.now();
  return {
    samples: tide.map(({ time, height }) => ({ height, left: leftOf(time) })),
    turns: turnsIn(board, period, width),
    needed: call ? tide.map(({ time }) => ({ left: leftOf(time), height: neededTide(board.rules, call.draught, time) })) : [],
    windows: call ? passableWindows(tide, board.rules, call.draught).map((window) => ({ ...window, ...spanOf(period, width, window.from, window.to) })) : null,
    nextHighWater: nextHighWater(board.tides, now >= period.from && now < period.to ? now : period.from),
  };
}

function useAvailableWidth() {
  const [available, setAvailable] = useState(0);
  const observe = useCallback((element: HTMLElement | null) => {
    if (!element) {
      return;
    }
    const read = () => {
      // A chart that is not laid out, for instance while a page is captured, keeps its last width.
      setAvailable((last) => element.clientWidth || last);
    };
    read();
    if (!('ResizeObserver' in window)) {
      return;
    }
    const observer = new ResizeObserver(read);
    observer.observe(element);
    return () => {
      observer.disconnect();
    };
  }, []);
  return { available, observe };
}

/** Everything the chart draws, in pixels on one time axis. */
export function useChartBehavior(input: ChartInput) {
  const { period, board } = input;
  const { available, observe } = useAvailableWidth();
  const stays = staysToDraw(input);
  const width = timelineWidth(available, stays, period, measureName);
  const chart = {
    width,
    ticks: ticksIn(period, width),
    berths: board.berths.map((berth) => {
      const placed = placeStays(stays.filter((stay) => stay.berth === berth.code), period, width, measureName);
      return { berth, stays: placed, lanes: laneCount(placed) };
    }),
    transits: transitsIn(stays, period, width),
    closures: board.closures
      .map((closure) => ({ closure, ...spanOf(period, width, Date.parse(closure.from), Date.parse(closure.to)) }))
      .filter((closure) => closure.width > 0),
    channelDepth: rulesAt(board.rules, period.from)?.channelDepth ?? 0,
    deepest: Math.max(...board.berths.map((berth) => berth.depth)) + Math.max(...board.tides.map((point) => point.height)),
    ...waterIn(input, width),
  };
  return { chart, observe };
}

export type Chart = ReturnType<typeof useChartBehavior>['chart'];
