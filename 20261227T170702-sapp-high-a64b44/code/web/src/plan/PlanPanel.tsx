import type { BoardResponse, CallResponse } from '../api/schema';
import type { Period } from '../shared/time';
import { PlanView } from './PlanView';
import { usePlanBehavior } from './usePlanBehavior';

interface PlanPanelProps {
  call: CallResponse;
  board: BoardResponse;
  passable: Period[];
  onClose: () => void;
}

export function PlanPanel({ call, board, passable, onClose }: PlanPanelProps) {
  const plan = usePlanBehavior(call, board);
  return <PlanView {...plan} passable={passable} onClose={onClose} />;
}
