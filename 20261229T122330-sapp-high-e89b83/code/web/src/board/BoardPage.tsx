import { useDayPlanBehavior } from '../dayPlan/useDayPlanBehavior';
import { BoardView } from './BoardView';
import { useBoardBehavior } from './useBoardBehavior';

export function BoardPage() {
  return <BoardView behavior={useBoardBehavior()} dayPlan={useDayPlanBehavior()} />;
}
