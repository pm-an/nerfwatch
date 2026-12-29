import type { BoardResponse, CallResponse } from '../api/schema';
import { heightAt, isHighWater, neededHeight, nextHighWater, passableWindows, rulesAt, toWaters, type Water } from '../tide/tide';
import { formatClock, formatDay, HOUR, midnightAtOrBefore, type Period } from '../time/time';
import { overlaps, placeLabels, spanOf, toLanes, xAt, type ChartStay } from './layout';
import { useScale } from './useScale';

export const TIDE_HEIGHT = 144;

const TICK_EVERY = 6 * HOUR;
const CURVE_STEP = HOUR / 2;
const CURVE_MARGIN = 24;

export interface ChartInput {
  board: BoardResponse;
  period: Period;
  stays: ChartStay[];
  chosen: CallResponse | undefined;
  now: number;
}

function timesIn(period: Period, step: number): number[] {
  const first = Math.ceil(period.from / step) * step;
  return Array.from({ length: Math.ceil((period.to - first) / step) }, (_, i) => first + i * step);
}

function drawTide(waters: Water[], period: Period, width: number) {
  const curve = [period.from, ...timesIn(period, CURVE_STEP), period.to].flatMap((time) => {
    const height = heightAt(waters, time);
    return height === null ? [] : [{ x: xAt(time, period, width), height }];
  });
  const heights = curve.map((point) => point.height);
  const lowest = Math.min(...heights);
  const range = Math.max(...heights) - lowest || 1;
  const shareOf = (height: number) => (height - lowest) / range;
  const yOf = (height: number) => TIDE_HEIGHT - CURVE_MARGIN - shareOf(height) * (TIDE_HEIGHT - 2 * CURVE_MARGIN);
  return {
    curve: curve.map(({ x, height }) => ({ x, y: yOf(height), share: shareOf(height) })),
    yWithin: (height: number) => (height >= lowest && height <= lowest + range ? yOf(height) : null),
  };
}

export function useChartBehavior({ board, period, stays, chosen, now }: ChartInput) {
  const { scale, chartRef } = useScale();
  const waters = toWaters(board.tides);
  const tide = drawTide(waters, period, scale.width);
  const isNowInView = now >= period.from && now < period.to;
  const turns = waters.flatMap((water, index) => {
    const label = { x: xAt(water.at, period, scale.width), text: `${water.height.toFixed(1)} m ${formatClock(water.at)}` };
    return water.at >= period.from && water.at < period.to ? [{ ...label, key: water.at, isHigh: isHighWater(waters, index) }] : [];
  });
  const rules = rulesAt(board.rules, period.from);

  return {
    chartRef,
    curve: tide.curve,
    neededY: chosen && rules ? tide.yWithin(neededHeight(rules, chosen.draught)) : null,
    highs: placeLabels(turns.filter((turn) => turn.isHigh), scale),
    lows: placeLabels(turns.filter((turn) => !turn.isHigh), scale),
    nextHigh: nextHighWater(waters, isNowInView ? now : period.from),
    ticks: placeLabels(
      timesIn(period, TICK_EVERY).map((time) => {
        const isMidnight = time === midnightAtOrBefore(time);
        return { key: time, x: xAt(time, period, scale.width), text: isMidnight ? formatDay(time) : formatClock(time), isMidnight };
      }),
      scale,
    ),
    windows: chosen
      ? passableWindows(waters, board.rules, chosen.draught, period).map((window) => ({ key: window.from, ...spanOf(window, period, scale.width) }))
      : [],
    closures: board.closures.flatMap((closure) => {
      const closed = { from: Date.parse(closure.from), to: Date.parse(closure.to) };
      return overlaps(closed, period) ? [{ ...closed, id: closure.id, reason: closure.reason, span: spanOf(closed, period, scale.width) }] : [];
    }),
    berths: board.berths.map((berth) => ({
      berth,
      lanes: toLanes(stays.filter((stay) => stay.berth === berth.code), period, scale),
    })),
  };
}

export type ChartModel = Omit<ReturnType<typeof useChartBehavior>, 'chartRef'>;
