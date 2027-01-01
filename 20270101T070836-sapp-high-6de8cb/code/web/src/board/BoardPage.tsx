import { useDayPlanBehavior } from '../dayPlan/useDayPlanBehavior';
import { BoardView } from './BoardView';
import { useBoardBehavior } from './useBoardBehavior';

export function BoardPage() {
  const board = useBoardBehavior();
  const { keepOpenButton, ...dayPlan } = useDayPlanBehavior(board.period);
  return <BoardView board={board} dayPlan={dayPlan} keepOpenButton={keepOpenButton} />;
}
