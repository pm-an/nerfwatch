import { useDayPlanBehavior } from '../dayplan/useDayPlanBehavior';
import { BoardView } from './BoardView';
import { offeredStays } from './offeredStays';
import { useBoardBehavior } from './useBoardBehavior';

export function BoardPage() {
  const model = useBoardBehavior();
  const dayPlan = useDayPlanBehavior(model.from);
  const offered = offeredStays(model.gone ? undefined : model.call, model.suggestion.slot, dayPlan.offered);
  return <BoardView model={model} dayPlan={dayPlan} offered={offered} />;
}
