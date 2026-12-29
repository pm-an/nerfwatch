import { DAY, formatClock, formatDay, HOUR } from '../time/time';
import { CHART_WIDTH } from './layout';

const TICK_STEP = 6 * HOUR;
const LABEL_WIDTH = 4;

export interface Tick {
  at: number;
  left: number;
  isDay: boolean;
  /** Missing where the text would leave the chart. */
  label: string | undefined;
}

export function layoutTicks(start: number, end: number): Tick[] {
  const ticks: Tick[] = [];
  for (let at = Math.ceil(start / TICK_STEP) * TICK_STEP; at < end; at += TICK_STEP) {
    const left = (at - start) / (end - start);
    const isDay = at % DAY === 0;
    const text = isDay ? formatDay(at) : formatClock(at);
    ticks.push({ at, left, isDay, label: left * CHART_WIDTH + LABEL_WIDTH <= CHART_WIDTH ? text : undefined });
  }
  return ticks;
}
