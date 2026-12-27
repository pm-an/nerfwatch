import { useQuery } from '@tanstack/react-query';
import { useEffect, useMemo, useState } from 'react';
import { useTranslation } from 'react-i18next';
import type { BoardResponse, CallResponse } from '../api/schema';
import type { ProposedStay } from '../dayPlan/useDayPlanBehavior';
import { suggestionQuery } from '../harbour/queries';
import { nextHighWater, passableSpans, rulesAt, sampleTide, type TimeSpan } from '../harbour/tide';
import { HOUR, MINUTE } from '../time/time';
import { layoutRow, positionOf, type ChartScale, type ChartStay } from './layout';
import { textWidth } from './textWidth';

const NARROWEST_CHART = 880;
const TICK = 6 * HOUR;
/** Room for the text of a tick. One closer to the right edge gets no text. */
const TICK_TEXT = 56;
const SCROLL_MARGIN = 24;

interface ChartInput {
  board: BoardResponse;
  period: TimeSpan;
  loadedAt: number;
  chosen: CallResponse | undefined;
  proposal: readonly ProposedStay[] | undefined;
}

/** The width of an element, followed while it changes. */
function useWidth(element: HTMLElement | null): number {
  const [width, setWidth] = useState(0);
  useEffect(() => {
    if (!element || !('ResizeObserver' in window)) {
      return undefined;
    }
    const observer = new ResizeObserver(() => { setWidth(element.clientWidth); });
    observer.observe(element);
    return () => { observer.disconnect(); };
  }, [element]);
  return width;
}

function plannedStays(calls: readonly CallResponse[], transitAt: (time: number) => number): ChartStay[] {
  return calls.flatMap((call) => {
    if (call.status !== 'Planned' || call.plannedBerth === null || call.plannedArrival === null) {
      return [];
    }
    const arrival = Date.parse(call.plannedArrival);
    return [{
      callId: call.id,
      vessel: call.vesselName,
      berth: call.plannedBerth,
      arrival,
      departure: arrival + call.stayMinutes * MINUTE,
      transit: transitAt(arrival),
      kind: 'planned' as const,
    }];
  });
}

/** The parts of a period that are in none of the given spans, which are in order and apart. */
function outside(spans: readonly TimeSpan[], period: TimeSpan): TimeSpan[] {
  const starts = [period.from, ...spans.map((span) => span.to)];
  const ends = [...spans.map((span) => span.from), period.to];
  return starts.map((from, index) => ({ from, to: ends[index] ?? from })).filter((span) => span.to > span.from);
}

function useSuggestedStay({ chosen, proposal }: ChartInput): ProposedStay[] {
  const suggestion = useQuery({ ...suggestionQuery(chosen?.id ?? ''), enabled: chosen !== undefined && proposal === undefined });
  const slot = suggestion.data?.slot;
  if (!chosen || !slot || proposal) {
    return [];
  }
  return [{
    callId: chosen.id,
    vessel: chosen.vesselName,
    berth: slot.berth,
    arrival: Date.parse(slot.arrival),
    stayMinutes: chosen.stayMinutes,
  }];
}

function useScrollIntoSight(scroller: HTMLElement | null, left: number | undefined) {
  useEffect(() => {
    if (scroller && left !== undefined) {
      const isInSight = left >= scroller.scrollLeft && left <= scroller.scrollLeft + scroller.clientWidth - SCROLL_MARGIN;
      scroller.scrollLeft = isInSight ? scroller.scrollLeft : left - scroller.clientWidth / 4;
    }
  }, [scroller, left]);
}

function ticksOf(scale: ChartScale) {
  const { period, width } = scale;
  const first = Math.ceil(period.from / TICK) * TICK;
  return Array.from({ length: (period.to - period.from) / TICK }, (_, index) => first + index * TICK)
    .filter((time) => time < period.to)
    .map((time) => ({ time, left: positionOf(time, scale) }))
    .map((tick) => ({ ...tick, hasText: tick.left + TICK_TEXT <= width }));
}

export function useChartBehavior(input: ChartInput) {
  const { board, period, loadedAt, chosen, proposal } = input;
  const { t } = useTranslation();
  const [scroller, setScroller] = useState<HTMLElement | null>(null);
  const width = Math.max(useWidth(scroller), NARROWEST_CHART);
  const scale = { period, width };
  const suggested = useSuggestedStay(input);
  const transitAt = (time: number) => (rulesAt(board.rules, time)?.transitMinutes ?? 0) * MINUTE;
  const stays: ChartStay[] = [
    ...plannedStays(board.calls, transitAt),
    ...(proposal ?? suggested).map(({ callId, vessel, berth, arrival, stayMinutes }) => ({
      callId,
      vessel: vessel ?? t('dayPlan.unknownShip'),
      berth,
      arrival,
      departure: arrival + stayMinutes * MINUTE,
      transit: transitAt(arrival),
      kind: 'proposed' as const,
    })),
  ];
  const strip = (span: TimeSpan) => {
    const left = positionOf(span.from, scale);
    return { key: span.from, left, width: positionOf(span.to, scale) - left };
  };

  const suggestedArrival = suggested[0]?.arrival;
  useScrollIntoSight(scroller, suggestedArrival === undefined ? undefined : positionOf(suggestedArrival, scale));

  const { tides } = board;
  const samples = useMemo(() => sampleTide(tides, { from: period.from, to: period.to }), [tides, period.from, period.to]);
  const isNowInView = loadedAt >= period.from && loadedAt < period.to;
  return {
    setScroller,
    width,
    ticks: ticksOf(scale),
    samples,
    highWater: nextHighWater(tides, isNowInView ? loadedAt : period.from),
    rows: board.berths.map((berth) => ({ berth, ...layoutRow(stays.filter((stay) => stay.berth === berth.code), scale, textWidth) })),
    closures: board.closures.map((closure) => {
      const span = { from: Date.parse(closure.from), to: Date.parse(closure.to) };
      return { id: closure.id, reason: closure.reason, ...span, strip: strip(span) };
    }),
    shallow: chosen ? outside(passableSpans(chosen, tides, board.rules, period), period).map(strip) : [],
    chosenId: chosen?.id,
  };
}

export type ChartBehavior = ReturnType<typeof useChartBehavior>;
