import { useTranslation } from 'react-i18next';
import { CallListView } from '../calls/CallListView';
import { HarbourChartView } from '../chart/HarbourChartView';
import { DayPlanRegion } from '../dayPlan/DayPlanRegion';
import { PlanRegion } from '../plan/PlanRegion';
import { Button } from '../shared/Button';
import { planDayId } from '../shared/elementIds';
import { Notice } from '../shared/Notice';
import type { useBoardBehavior } from './useBoardBehavior';

type BoardViewProps = ReturnType<typeof useBoardBehavior>;

function Header({ period, onEarlier, onLater, dayPlan }: BoardViewProps) {
  const { t } = useTranslation();
  return (
    <header className="flex flex-wrap items-end justify-between gap-x-8 gap-y-4 border-b-4 border-double border-ink pb-4">
      <div>
        <h1 className="font-chart text-title leading-tight">{t('app.title')}</h1>
        <p className="min-h-6 text-ink-soft">{period ? t('board.period', period) : null}</p>
      </div>
      <div className="flex flex-wrap gap-3">
        <Button tone="quiet" onClick={onEarlier} disabled={!period}>
          {t('board.earlier')}
        </Button>
        <Button tone="quiet" onClick={onLater} disabled={!period}>
          {t('board.later')}
        </Button>
        <Button id={planDayId} onClick={dayPlan.onPlan} disabled={!dayPlan.canPlan}>
          {t('dayPlan.open')}
        </Button>
      </div>
    </header>
  );
}

function Messages({ isLoading, isFailed, onRetry, dayPlan }: BoardViewProps) {
  const { t } = useTranslation();
  return (
    <>
      {isLoading ? <Notice tone="progress">{t('board.loading')}</Notice> : null}
      {isFailed ? (
        <div className="grid justify-items-start gap-3">
          <Notice tone="problem">{t('board.failed')}</Notice>
          <Button onClick={onRetry}>{t('board.retry')}</Button>
        </div>
      ) : null}
      {dayPlan.isPlanning ? <Notice tone="progress">{t('dayPlan.planning')}</Notice> : null}
      {dayPlan.problem ? <Notice tone="problem">{t(`dayPlan.${dayPlan.problem}`)}</Notice> : null}
    </>
  );
}

export function BoardView(props: BoardViewProps) {
  const { t } = useTranslation();
  const { chart, waiting, toReplan, selectedId, onChoose, plan, dayPlan } = props;
  return (
    <main className="grid grid-cols-1 gap-5 p-4 md:p-6">
      <Header {...props} />
      <Messages {...props} />
      {chart ? (
        <div className="grid grid-cols-1 items-start gap-6 lg:grid-cols-[minmax(0,1fr)_17rem]">
          <div className="grid min-w-0 grid-cols-1 gap-6">
            <HarbourChartView chart={chart} selectedId={selectedId} onChoose={onChoose} />
            {dayPlan.region ? <DayPlanRegion {...dayPlan.region} /> : null}
            {plan ? <PlanRegion key={plan.call.id} {...plan} /> : null}
          </div>
          <aside aria-label={t('board.calls')} className="grid min-w-0 gap-6 sm:grid-cols-2 lg:grid-cols-1">
            <CallListView title={t('calls.waiting')} calls={waiting} selectedId={selectedId} onChoose={onChoose} />
            <CallListView title={t('calls.replan')} calls={toReplan} selectedId={selectedId} onChoose={onChoose} />
          </aside>
        </div>
      ) : null}
    </main>
  );
}
