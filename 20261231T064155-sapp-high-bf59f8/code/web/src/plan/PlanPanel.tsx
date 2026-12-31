import type { Board, Call } from '../api/client';
import { PlanView } from './PlanView';
import { usePlanBehavior } from './usePlanBehavior';

interface PlanPanelProps {
  call: Call;
  gone: boolean;
  board: Board;
  from: number;
  onClose: () => void;
}

export function PlanPanel({ call, gone, board, from, onClose }: PlanPanelProps) {
  const model = usePlanBehavior(call, board, from);

  return <PlanView call={call} gone={gone} berths={board.berths} model={model} onClose={onClose} />;
}
