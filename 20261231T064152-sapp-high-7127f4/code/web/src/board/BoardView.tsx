import { useTranslation } from 'react-i18next';
import { CallListView } from '../calls/CallListView';
import { ChartView } from '../chart/ChartView';
import { DayPlanView } from '../day-plan/DayPlanView';
import { PlanPanel } from '../plan/PlanPanel';
import { Button } from '../shared/Button';
import { Notice } from '../shared/Notice';
import { BoardHeaderView } from './BoardHeaderView';
import type { useBoardBehavior } from './useBoardBehavior';

type BoardViewProps = ReturnType<typeof useBoardBehavior>;

export function BoardView(props: BoardViewProps) {
  const { t } = useTranslation();
  const { board, dayPlan, from, selected, selectedId } = props;
  return (
    <main className="mx-auto grid max-w-480 gap-5 p-4 sm:p-6">
      <BoardHeaderView {...props} />
      {props.isLoading ? <Notice tone="progress">{t('board.loading')}</Notice> : null}
      {props.isFailed ? (
        <Notice tone="problem">
          <div className="flex flex-wrap items-center gap-4">
            <span>{t('board.failed')}</span>
            <Button tone="quiet" onClick={props.retry}>
              {t('board.retry')}
            </Button>
          </div>
        </Notice>
      ) : null}
      {dayPlan.isPlanning ? <Notice tone="progress">{t('dayPlan.planning')}</Notice> : null}
      {dayPlan.problem ? <Notice tone="problem">{t(`dayPlan.${dayPlan.problem}`)}</Notice> : null}
      {board && from ? (
        <div className="grid items-start gap-5 lg:grid-cols-[18rem_minmax(0,1fr)]">
          <div className="grid gap-5 sm:grid-cols-2 lg:grid-cols-1">
            <CallListView title={t('calls.waiting')} calls={props.waiting} selectedId={selectedId} onChoose={props.choose} />
            <CallListView title={t('calls.replan')} calls={props.toReplan} selectedId={selectedId} onChoose={props.choose} />
          </div>
          <div className="grid min-w-0 gap-5">
            <ChartView
              board={board}
              from={from}
              readAt={props.readAt}
              stays={props.stays}
              selected={selected}
              onChoose={props.choose}
            />
            {dayPlan.proposal ? <DayPlanView {...dayPlan} proposal={dayPlan.proposal} /> : null}
            {selected ? (
              <PlanPanel key={selected.id} call={selected} board={board} from={from} onClose={props.closePlan} />
            ) : selectedId === undefined ? null : (
              <div className="grid gap-3">
                {props.isGoneByConflict ? <Notice tone="problem">{t('plan.conflict')}</Notice> : null}
                <p>{t('plan.gone')}</p>
              </div>
            )}
          </div>
        </div>
      ) : null}
    </main>
  );
}
