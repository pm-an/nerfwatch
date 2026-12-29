import type { Board, Call } from '../api/client';
import { movingWindows, toTides } from '../tide';
import { PERIOD } from '../time';
import { PlanView } from './PlanView';
import { usePlanBehavior } from './usePlanBehavior';

interface PlanPanelProps {
  call: Call;
  board: Board;
  from: number;
  onClose: () => void;
}

export function PlanPanel({ call, board, from, onClose }: PlanPanelProps) {
  const { headingRef, plan } = usePlanBehavior(call, board.berths);
  const windows = movingWindows(plan.call, board.rules, toTides(board.tides), { from, to: from + PERIOD });
  return <PlanView plan={plan} headingRef={headingRef} berths={board.berths} windows={windows} onClose={onClose} />;
}
