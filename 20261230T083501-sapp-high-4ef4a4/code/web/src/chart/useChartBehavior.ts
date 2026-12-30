import type { Berth, Board, Call, Closure } from '../api/client';
import type { Period } from '../harbour/period';
import { plannedStays, type Stay } from '../harbour/stays';
import { isHighWater, movableWindows, nextHighWater, sampleTide, type TideSample } from '../harbour/tide';
import { HOUR } from '../shared/time';
import { useNow } from '../shared/useNow';
import { axisTimes, type Bar, chart, createScale, layOutBars, rowHeight, type Scale } from './layout';
import { useChartWidth } from './useChartWidth';

export interface ChartInput {
  board: Board;
  period: Period;
  chosen: Call | undefined;
  proposed: Stay[];
  onChoose: (callId: string) => void;
}

export interface BerthRow {
  berth: Berth;
  bars: Bar[];
  height: number;
}

export interface Band {
  from: number;
  left: number;
  width: number;
}

export interface Sounding {
  time: number;
  height: number;
  left: number;
  bottom: number;
}

const TIDE_MARGIN = 0.3;

function drawTide(board: Board, period: Period, windows: Period[], scale: Scale) {
  const heights = board.tides.map((point) => point.height);
  const lowest = Math.min(...heights);
  const span = Math.max(Math.max(...heights) - lowest, 1);
  const share = (height: number) => TIDE_MARGIN + ((height - lowest) / span) * (1 - 2 * TIDE_MARGIN);
  const toPoint = ({ time, height }: TideSample) => ({ x: scale.at(time), y: (1 - share(height)) * chart.tideHeight, share: share(height) });
  const curveBetween = ({ from, to }: Period) => sampleTide(board.tides, { from, to }).map(toPoint);
  const soundings: Sounding[] = board.tides.flatMap((point, index) => {
    const time = Date.parse(point.at);
    const isInside = time >= period.from + HOUR && time <= period.to - HOUR;
    return isInside && isHighWater(board.tides, index)
      ? [{ time, height: point.height, left: scale.at(time), bottom: share(point.height) * chart.tideHeight }]
      : [];
  });
  return { curve: curveBetween(period), openWater: windows.map((window) => ({ from: window.from, curve: curveBetween(window) })), soundings };
}

export type TideDrawing = ReturnType<typeof drawTide>;

const toBand = (scale: Scale, from: number, to: number): Band => ({ from, left: scale.at(from), width: scale.at(to) - scale.at(from) });

const toClosureBand = (scale: Scale, closure: Closure) => ({
  closure,
  ...toBand(scale, Date.parse(closure.from), Date.parse(closure.to)),
});

export function useChartBehavior({ board, period, chosen, proposed, onChoose }: ChartInput) {
  const now = useNow();
  const { width, frame } = useChartWidth();
  const scale = createScale(period, width);
  const stays = [...plannedStays(board.calls, board.rules), ...proposed];
  const rows: BerthRow[] = board.berths.map((berth) => {
    const bars = layOutBars(
      stays.filter((stay) => stay.berth === berth.code),
      period,
      scale,
    );
    return { berth, bars, height: rowHeight(bars) };
  });
  const windows = chosen ? movableWindows(chosen, board.tides, board.rules, period) : [];
  return {
    frame,
    width,
    rows,
    tide: drawTide(board, period, windows, scale),
    highWater: nextHighWater(board.tides, period, now),
    axis: axisTimes(period).map((time) => ({ time, left: scale.at(time) })),
    windows: windows.map((window) => toBand(scale, window.from, window.to)),
    closures: board.closures.map((closure) => toClosureBand(scale, closure)),
    nowAt: now > period.from && now < period.to ? scale.at(now) : null,
    chosenId: chosen?.id,
    onChoose,
  };
}

export type ChartProps = ReturnType<typeof useChartBehavior>;
