import { BoardPageView } from './BoardPageView';
import { useBoardPageBehavior } from './useBoardPageBehavior';

export function BoardPage() {
  return <BoardPageView {...useBoardPageBehavior()} />;
}
