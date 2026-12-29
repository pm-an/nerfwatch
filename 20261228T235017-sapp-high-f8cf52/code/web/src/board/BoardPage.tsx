import { useSuggestion } from '../api/queries';
import { useChartBehavior } from '../chart/useChartBehavior';
import { useDayPlanBehavior } from '../dayPlan/useDayPlanBehavior';
import { BoardView } from './BoardView';
import { useBoardBehavior } from './useBoardBehavior';

const EMPTY = { berths: [], calls: [], closures: [], tides: [], rules: [] };

export function BoardPage() {
  const harbour = useBoardBehavior();
  const { openRef, headingRef, dayPlan } = useDayPlanBehavior();
  const suggestion = useSuggestion(harbour.selected);
  const chart = useChartBehavior({
    board: harbour.board ?? EMPTY,
    from: harbour.from ?? 0,
    selected: harbour.selected,
    suggestion: suggestion.data?.slot,
    proposed: dayPlan.proposal?.stays ?? [],
  });
  return (
    <BoardView
      harbour={harbour}
      dayPlan={dayPlan}
      chart={harbour.from === undefined ? undefined : chart}
      openRef={openRef}
      headingRef={headingRef}
    />
  );
}
