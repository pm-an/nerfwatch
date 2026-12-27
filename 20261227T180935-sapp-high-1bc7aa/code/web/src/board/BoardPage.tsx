import { useDayPlanBehavior } from '../dayPlan/useDayPlanBehavior';
import { BoardView } from './BoardView';
import { HarbourPanel } from './HarbourPanel';
import { useBoardBehavior } from './useBoardBehavior';

export function BoardPage() {
  const board = useBoardBehavior();
  const dayPlan = useDayPlanBehavior(board.period, board.board);
  return (
    <BoardView
      period={board.period}
      isLoading={board.isLoading}
      failed={board.failed}
      dayPlan={dayPlan}
      onEarlier={board.showEarlier}
      onLater={board.showLater}
      onRetry={board.retry}
    >
      {board.period && board.board ? (
        <HarbourPanel period={board.period} board={board.board} callId={board.callId} dayPlan={dayPlan} onChoose={board.choose} />
      ) : null}
    </BoardView>
  );
}
