import type { BoardResponse, CallResponse } from '../api/schema';
import { PlanView } from './PlanView';
import { usePlanBehavior } from './usePlanBehavior';

interface PlanPanelProps {
  call: CallResponse;
  board: BoardResponse;
  from: number;
  onClose: () => void;
}

export function PlanPanel({ call, board, from, onClose }: PlanPanelProps) {
  return <PlanView model={usePlanBehavior(call, board, from)} onClose={onClose} />;
}
