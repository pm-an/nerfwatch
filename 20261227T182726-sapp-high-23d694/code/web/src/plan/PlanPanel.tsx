import type { BoardResponse } from '../api/schema';
import type { Period } from '../board/period';
import { useFocusWhileOpen } from '../shared/useFocusWhileOpen';
import { PlanView } from './PlanView';
import { usePlanBehavior } from './usePlanBehavior';

interface PlanPanelProps {
  callId: string;
  board: BoardResponse;
  period: Period;
  onClose: () => void;
}

export function PlanPanel({ callId, board, period, onClose }: PlanPanelProps) {
  const behavior = usePlanBehavior({ callId, board, period });
  const region = useFocusWhileOpen<HTMLElement>();
  return <PlanView {...behavior} region={region} onClose={onClose} />;
}
