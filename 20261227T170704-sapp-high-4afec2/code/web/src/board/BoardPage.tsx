import { useDayPlanBehavior } from '../dayPlan/useDayPlanBehavior';
import { BoardView } from './BoardView';
import { useBoardBehavior } from './useBoardBehavior';

export function BoardPage() {
  const board = useBoardBehavior();
  const dayPlan = useDayPlanBehavior(board.period?.from ?? null);
  return <BoardView {...board} dayPlan={dayPlan} />;
}
