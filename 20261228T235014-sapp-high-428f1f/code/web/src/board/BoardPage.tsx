import { BoardView } from './BoardView';
import { useBoardBehavior } from './useBoardBehavior';

export function BoardPage() {
  return <BoardView model={useBoardBehavior()} />;
}
