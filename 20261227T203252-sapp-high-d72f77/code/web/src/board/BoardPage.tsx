import '../chart/chart.css';
import { toBars } from '../chart/bars';
import { useDayPlanBehavior } from '../dayPlan/useDayPlanBehavior';
import { useSuggestion } from '../plan/useSuggestion';
import { BoardView } from './BoardView';
import { useBoardBehavior } from './useBoardBehavior';

export function BoardPage() {
  const harbour = useBoardBehavior();
  const dayPlan = useDayPlanBehavior(harbour.start);
  const slot = useSuggestion(harbour.selected).data?.slot;
  const suggestion = harbour.selected && slot ? { call: harbour.selected, slot } : undefined;
  const bars = harbour.board ? toBars(harbour.board, suggestion, dayPlan.proposal?.stays ?? []) : [];
  return <BoardView harbour={harbour} dayPlan={dayPlan} bars={bars} />;
}
