import type { BoardResponse, CallResponse } from '../api/schema';
import type { TimeSpan } from '../harbour/tide';
import { PlanView } from './PlanView';
import { usePlanBehavior } from './usePlanBehavior';

interface PlanPanelProps {
  call: CallResponse;
  board: BoardResponse;
  period: TimeSpan;
  onClose: () => void;
}

export function PlanPanel({ call, board, period, onClose }: PlanPanelProps) {
  return <PlanView {...usePlanBehavior(call, board, period)} onClose={onClose} />;
}
