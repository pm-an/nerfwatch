import { CallListView } from '../calls/CallListView';
import { ChartView } from '../chart/ChartView';
import { useChartBehavior } from '../chart/useChartBehavior';
import { DayPlanButtonView, DayPlanView } from '../dayPlan/DayPlanView';
import { useDayPlanBehavior } from '../dayPlan/useDayPlanBehavior';
import { PlanPanel } from '../plan/PlanPanel';
import type { Board } from '../api/client';
import { BoardView } from './BoardView';
import { useBoardBehavior, type BoardModel } from './useBoardBehavior';
import type { DayPlanModel } from '../dayPlan/useDayPlanBehavior';

function Chart({ board, data, from, dayPlan }: { board: BoardModel; data: Board; from: number; dayPlan: DayPlanModel }) {
  const { selected, slot } = board;
  const suggested =
    selected && slot
      ? [{ callId: selected.id, vessel: selected.vesselName, stayMinutes: selected.stayMinutes, ...slot }]
      : [];
  const proposed = dayPlan.proposal?.stays ?? [];
  const model = useChartBehavior(data, from, [...proposed, ...suggested], selected);

  return <ChartView model={model} selectedId={selected?.id} onChoose={board.choose} />;
}

export function BoardPage() {
  const board = useBoardBehavior();
  const { from, data, selected } = board;
  const dayPlan = useDayPlanBehavior(from);
  const open = board.waiting.length + board.replan.length;

  return (
    <BoardView
      from={from}
      loading={board.loading}
      failed={board.failed}
      onRetry={board.retry}
      onMove={board.move}
      dayPlanButton={<DayPlanButtonView disabled={open === 0 || dayPlan.planning} onPlan={dayPlan.plan} />}
      chart={data && from !== null ? <Chart board={board} data={data} from={from} dayPlan={dayPlan} /> : null}
      sidebar={
        data ? (
          <>
            <DayPlanView model={dayPlan} />
            {selected ? (
              <PlanPanel
                key={selected.id}
                call={selected}
                gone={board.gone}
                board={data}
                from={from ?? 0}
                onClose={() => { board.choose(undefined); }}
              />
            ) : null}
            <CallListView title="calls.waiting" calls={board.waiting} selectedId={selected?.id} onChoose={board.choose} />
            <CallListView title="calls.replan" calls={board.replan} selectedId={selected?.id} onChoose={board.choose} />
          </>
        ) : null
      }
    />
  );
}
