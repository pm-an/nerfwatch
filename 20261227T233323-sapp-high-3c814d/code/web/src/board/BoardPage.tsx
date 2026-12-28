import { useTranslation } from 'react-i18next';
import type { BoardResponse, CallResponse } from '../api/schema';
import { CallListView } from '../calls/CallListView';
import { DayPlanView } from '../dayPlan/DayPlanView';
import { useDayPlanBehavior } from '../dayPlan/useDayPlanBehavior';
import { movementWindows, neededTide, toPoints, type Span } from '../harbour/tide';
import { PlanView } from '../plan/PlanView';
import { usePlanBehavior } from '../plan/usePlanBehavior';
import { BoardView } from './BoardView';
import { ChartView } from './ChartView';
import { chartStays } from './chartStays';
import { useBoardBehavior } from './useBoardBehavior';

type Behavior = ReturnType<typeof useBoardBehavior>;
type LoadedProps = Behavior & { board: BoardResponse; period: Span };

interface PlanPanelProps {
  call: CallResponse;
  board: BoardResponse;
  period: Span;
  onSaved: (call: CallResponse) => void;
}

function PlanPanel({ call, board, period, onSaved }: PlanPanelProps) {
  const { headingRef, ...plan } = usePlanBehavior(call, board, period, onSaved);
  return <PlanView {...plan} headingRef={headingRef} call={call} />;
}

function Harbour(props: LoadedProps) {
  const { t } = useTranslation();
  const { board, period, chosen, waiting, replan, choose } = props;
  const { sectionRef, headingRef, ...dayPlan } = useDayPlanBehavior(period.from, waiting.length + replan.length);
  const points = toPoints(board.tides);
  const { loadedAt } = props;

  return (
    <div className="grid grid-cols-1 items-start gap-4 lg:grid-cols-[minmax(0,1fr)_22rem]">
      <ChartView
        berths={board.berths}
        stays={chartStays(board, dayPlan.proposal?.stays ?? [], props.suggested)}
        closures={board.closures}
        points={points}
        period={period}
        after={loadedAt >= period.from && loadedAt < period.to ? loadedAt : period.from}
        windows={chosen ? movementWindows(points, board.rules, chosen.draught, period) : []}
        needed={chosen ? neededTide(board.rules, period.from, chosen.draught) : undefined}
        chosenId={chosen?.id}
        onChoose={choose}
      />
      <div className="grid min-w-0 grid-cols-1 gap-4">
        <DayPlanView {...dayPlan} sectionRef={sectionRef} headingRef={headingRef} />
        {chosen ? <PlanPanel key={chosen.id} call={chosen} board={board} period={period} onSaved={props.remember} /> : null}
        <CallListView title={t('calls.waiting')} calls={waiting} chosenId={chosen?.id} onChoose={choose} />
        <CallListView title={t('calls.replan')} calls={replan} chosenId={chosen?.id} onChoose={choose} />
      </div>
    </div>
  );
}

export function BoardPage() {
  const behavior = useBoardBehavior();
  const { board, period } = behavior;
  return (
    <BoardView period={period} failed={behavior.failed} retry={behavior.retry} earlier={behavior.earlier} later={behavior.later}>
      {board && period ? <Harbour {...behavior} board={board} period={period} /> : null}
    </BoardView>
  );
}
