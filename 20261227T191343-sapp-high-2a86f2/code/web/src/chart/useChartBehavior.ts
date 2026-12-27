import { useEffect, useMemo, useRef, useState } from 'react';
import type { Berth, BoardResponse, CallResponse, ClosureResponse } from '../api/schema';
import { hour, periodEnd, periodHours } from '../shared/time';
import { textWidth } from '../shared/textWidth';
import { extentOf, layOutBerth, overlaps, positionOf, type BerthLayout, type ChartStay, type Scale } from './layout';
import { drawTide, type TideDrawing } from './tideDrawing';
import { passableSpans, toWater, transitAt } from './tide';

const narrowestWidth = 900;
const hoursPerTick = 6;
const namePadding = 8;
const scrollMargin = 60;

export interface ChartInput {
  board: BoardResponse;
  from: number;
  chosen: CallResponse | undefined;
  proposed: readonly ChartStay[];
  choose: (callId: string) => void;
}

export interface BerthRow extends BerthLayout {
  berth: Berth;
}

export interface ClosureBand {
  closure: ClosureResponse;
  left: number;
  width: number;
}

const toPlannedStays = ({ calls, rules }: BoardResponse): ChartStay[] =>
  calls.flatMap((call) => {
    if (call.status !== 'Planned' || call.plannedBerth === null || call.plannedArrival === null) {
      return [];
    }
    const arrival = Date.parse(call.plannedArrival);
    return {
      key: call.id,
      callId: call.id,
      vessel: call.vesselName,
      berth: call.plannedBerth,
      arrival,
      stayMinutes: call.stayMinutes,
      transit: transitAt(rules, arrival),
      isProposed: false,
    };
  });

function layOutRows(board: BoardResponse, proposed: readonly ChartStay[], scale: Scale): BerthRow[] {
  const stays = [...toPlannedStays(board), ...proposed];
  return board.berths.map((berth) => ({
    berth,
    ...layOutBerth(
      stays.filter((stay) => stay.berth === berth.code),
      scale,
      (name) => textWidth(name) + namePadding,
    ),
  }));
}

const closureBands = (closures: readonly ClosureResponse[], scale: Scale): ClosureBand[] =>
  closures
    .map((closure) => ({ closure, span: { from: Date.parse(closure.from), to: Date.parse(closure.to) } }))
    .filter(({ span }) => overlaps(span, scale.period))
    .map(({ closure, span }) => ({ closure, ...extentOf(scale, span) }));

function useWidth(minimum: number) {
  const scroller = useRef<HTMLDivElement>(null);
  const [width, setWidth] = useState(minimum);
  useEffect(() => {
    const element = scroller.current;
    if (!element || typeof ResizeObserver === 'undefined') {
      return;
    }
    const observer = new ResizeObserver(() => {
      setWidth(Math.max(element.clientWidth, minimum));
    });
    observer.observe(element);
    return () => {
      observer.disconnect();
    };
  }, [minimum]);
  return { scroller, width };
}

export function useChartBehavior({ board, from, chosen, proposed, choose }: ChartInput) {
  const { scroller, width } = useWidth(narrowestWidth);
  const [openedAt] = useState(() => Date.now());

  const scale = useMemo<Scale>(() => ({ period: { from, to: periodEnd(from) }, width }), [from, width]);
  const tide = useMemo(() => toWater(board.tides), [board.tides]);
  const drawing: TideDrawing = useMemo(
    () => drawTide({ tide, scale, now: openedAt, chosen, rules: board.rules }),
    [tide, scale, openedAt, chosen, board.rules],
  );
  const rows = useMemo(() => layOutRows(board, proposed, scale), [board, proposed, scale]);
  const passable = useMemo(
    () => (chosen ? passableSpans(chosen, tide, board.rules, scale.period).map((span) => extentOf(scale, span)) : []),
    [chosen, tide, board.rules, scale],
  );

  const firstPreview = proposed.length > 0 ? Math.min(...proposed.map((stay) => positionOf(scale, stay.arrival))) : undefined;
  useEffect(() => {
    if (firstPreview !== undefined && scroller.current) {
      scroller.current.scrollLeft = firstPreview - scrollMargin;
    }
  }, [firstPreview, scroller]);

  return {
    scroller,
    width,
    ticks: Array.from({ length: periodHours / hoursPerTick }, (_, index) => {
      const at = from + index * hoursPerTick * hour;
      return { at, left: positionOf(scale, at) };
    }),
    drawing,
    rows,
    passable,
    closures: closureBands(board.closures, scale),
    chosenId: chosen?.id,
    choose,
  };
}

export type ChartViewProps = ReturnType<typeof useChartBehavior>;
