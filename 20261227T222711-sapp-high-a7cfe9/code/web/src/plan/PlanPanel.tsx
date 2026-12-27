import type { Board, Call } from '../api/client';
import { PERIOD } from '../api/queries';
import { channelWindows } from '../chart/water';
import { PlanView } from './PlanView';
import { usePlanBehavior } from './usePlanBehavior';

interface PlanPanelProps {
  call: Call;
  board: Board;
  from: number;
  onClose: () => void;
}

export function PlanPanel({ call, board, from, onClose }: PlanPanelProps) {
  const plan = usePlanBehavior(call, board.berths);
  const windows = channelWindows(board, call.draught, { from, to: from + PERIOD });
  return <PlanView call={call} berths={board.berths} windows={windows} plan={plan} onClose={onClose} />;
}
