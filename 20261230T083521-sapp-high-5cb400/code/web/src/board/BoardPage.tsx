import { plannedShips, proposedShips } from '../chart/ships';
import { useDayPlanBehavior } from '../dayplan/useDayPlanBehavior';
import { PlanPanel } from '../plan/PlanPanel';
import { BoardView } from './BoardView';
import { useBoardBehavior } from './useBoardBehavior';

export function BoardPage() {
  const view = useBoardBehavior();
  const day = useDayPlanBehavior(view.from);
  const { board, selected } = view;
  const ships = board
    ? [
        ...plannedShips(board.calls, board.rules),
        ...proposedShips(day.proposal?.stays ?? [], day.proposal?.calls ?? [], board.rules),
        ...view.suggested,
      ]
    : [];
  return (
    <BoardView
      view={view}
      day={day}
      ships={ships}
      panel={
        board && selected ? (
          <PlanPanel key={selected.id} call={selected} berths={board.berths} windows={view.windows} onClose={view.close} />
        ) : null
      }
    />
  );
}
