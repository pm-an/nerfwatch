import { BoardView } from './BoardView';
import { Harbour } from './Harbour';
import { useBoardBehavior } from './useBoardBehavior';

export function BoardPage() {
  const board = useBoardBehavior();
  return (
    <BoardView from={board.from} failed={board.failed} onRetry={board.retry} onMove={board.move}>
      {board.view ? (
        <Harbour
          view={board.view}
          loadedAt={board.loadedAt}
          selectedId={board.selectedId}
          onSelect={board.select}
          onClose={board.close}
        />
      ) : null}
    </BoardView>
  );
}
