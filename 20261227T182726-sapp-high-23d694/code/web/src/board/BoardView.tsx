import { useTranslation } from 'react-i18next';
import { CallListView } from '../calls/CallListView';
import { ChartView } from '../chart/ChartView';
import { DayPlanPanel } from '../dayPlan/DayPlanPanel';
import { PlanPanel } from '../plan/PlanPanel';
import { Button } from '../shared/Button';
import { Notice } from '../shared/Notice';
import { formatMoment } from '../time/time';
import type { useBoardBehavior } from './useBoardBehavior';

type BoardViewProps = ReturnType<typeof useBoardBehavior>;

export function BoardView(props: BoardViewProps) {
  const { board, chart, period, waiting, replan, chosenId, dayPlan, choose, close } = props;
  const { t } = useTranslation();
  return (
    <main className="mx-auto grid max-w-[120rem] gap-4 p-4 lg:p-6">
      <BoardHeaderView {...props} />
      <BoardNoticesView {...props} />
      {board && chart ? (
        <div className="grid items-start gap-6 lg:grid-cols-[minmax(0,1fr)_21rem]">
          <ChartView chart={chart} chosenId={chosenId} onChoose={choose} />
          <div className="grid gap-6">
            {dayPlan.hasProposal ? (
              <DayPlanPanel
                stays={dayPlan.stays}
                leftOut={dayPlan.leftOut}
                isSaving={dayPlan.isSaving}
                onAccept={dayPlan.accept}
                onDiscard={dayPlan.discard}
              />
            ) : null}
            {chosenId === undefined ? null : <PlanPanel key={chosenId} callId={chosenId} board={board} period={period} onClose={close} />}
            <CallListView title={t('calls.replan')} calls={replan} chosenId={chosenId} onChoose={choose} />
            <CallListView title={t('calls.waiting')} calls={waiting} chosenId={chosenId} onChoose={choose} />
          </div>
        </div>
      ) : null}
    </main>
  );
}

function BoardHeaderView({ board, period, dayPlan, moveEarlier, moveLater }: BoardViewProps) {
  const { t } = useTranslation();
  return (
    <header className="flex flex-wrap items-end justify-between gap-x-8 gap-y-3">
      <div>
        <h1 className="font-chart text-title">{t('app.title')}</h1>
        {board ? <p>{t('board.period', { from: formatMoment(period.from), to: formatMoment(period.to) })}</p> : null}
      </div>
      <div className="flex flex-wrap gap-3">
        <Button tone="quiet" onClick={moveEarlier}>
          {t('board.earlier')}
        </Button>
        <Button tone="quiet" onClick={moveLater}>
          {t('board.later')}
        </Button>
        <Button onClick={dayPlan.propose} disabled={!dayPlan.canPropose}>
          {t('dayPlan.open')}
        </Button>
      </div>
    </header>
  );
}

function BoardNoticesView({ isLoading, isFailed, retry, dayPlan }: BoardViewProps) {
  const { t } = useTranslation();
  return (
    <>
      {isLoading ? <Notice tone="progress">{t('board.loading')}</Notice> : null}
      {isFailed ? (
        <>
          <Notice tone="problem">{t('board.failed')}</Notice>
          <Button className="justify-self-start" onClick={retry}>
            {t('board.retry')}
          </Button>
        </>
      ) : null}
      {dayPlan.isPlanning ? <Notice tone="progress">{t('dayPlan.planning')}</Notice> : null}
      {dayPlan.problem ? <Notice tone="problem">{t(`dayPlan.${dayPlan.problem}`)}</Notice> : null}
    </>
  );
}
