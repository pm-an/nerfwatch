import { useMemo, useState } from 'react';
import type { Board, Call } from '../api/client';
import { toTides } from '../shared/water';
import { berthRows, closureMarks, ticks, type Stay } from './layout';
import { drawTide } from './tide';

export interface ChartProps {
  board: Board;
  from: number;
  chosen: Call | undefined;
  offered: readonly Stay[];
  onChoose: (callId: string) => void;
}

export function useChartBehavior({ board, from, chosen, offered, onChoose }: ChartProps) {
  const [now] = useState(() => Date.now());
  const rows = useMemo(() => berthRows(board, offered, from), [board, offered, from]);
  const closures = useMemo(() => closureMarks(board.closures, from), [board.closures, from]);
  const tide = useMemo(
    () => drawTide(toTides(board.tides), board.rules, chosen, from, now),
    [board.tides, board.rules, chosen, from, now],
  );
  return { rows, closures, tide, ticks: ticks(from), chosenId: chosen?.id, onChoose };
}

export type ChartModel = ReturnType<typeof useChartBehavior>;
