import { useDayPlanBehavior } from '../dayPlan/useDayPlanBehavior';
import { usePlanBehavior } from '../plan/usePlanBehavior';
import { BoardView } from './BoardView';
import { useBoardBehavior } from './useBoardBehavior';

export function BoardPage() {
  const board = useBoardBehavior();
  const plan = usePlanBehavior({
    board: board.board,
    period: board.period,
    call: board.selected,
    selectedId: board.selectedId,
    chartRef: board.chartRef,
  });
  const dayPlan = useDayPlanBehavior({ boardKey: board.boardKey, onClosed: board.focusChart });
  return <BoardView board={board} plan={plan} dayPlan={dayPlan} />;
}
