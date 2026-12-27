import { DayPlanView } from '../dayPlan/DayPlanView';
import { useDayPlanBehavior } from '../dayPlan/useDayPlanBehavior';
import { PlanPanel } from '../plan/PlanPanel';
import { BoardView } from './BoardView';
import { ChartView } from './ChartView';
import { useBoardBehavior } from './useBoardBehavior';
import { useChartBehavior } from './useChartBehavior';

export function BoardPage() {
  const model = useBoardBehavior();
  const dayPlan = useDayPlanBehavior(model.board, model.names);
  const chart = useChartBehavior(model, dayPlan.stays);
  const { board, from, selected } = model;

  return (
    <BoardView
      model={model}
      planDay={{ disabled: !dayPlan.canPlan || dayPlan.planning, onPlan: dayPlan.plan }}
      chart={chart ? <ChartView chart={chart} onChoose={model.choose} /> : null}
      panels={
        <>
          <DayPlanView model={dayPlan} />
          {board && from !== undefined && selected ? (
            <PlanPanel key={selected.id} call={selected} board={board} from={from} onClose={model.close} />
          ) : null}
        </>
      }
    />
  );
}
