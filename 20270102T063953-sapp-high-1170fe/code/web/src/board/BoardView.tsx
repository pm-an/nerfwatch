import { useTranslation } from 'react-i18next';
import { CallListView } from '../calls/CallListView';
import { Chart } from '../chart/Chart';
import { DayPlanView } from '../dayPlan/DayPlanView';
import { PlanPanel } from '../plan/PlanPanel';
import { Button } from '../shared/Button';
import { Notice } from '../shared/Notice';
import type { BoardBehavior } from './useBoardBehavior';

function HeaderView({ board, periodName, dayPlan, onEarlier, onLater }: BoardBehavior) {
  const { t } = useTranslation();
  return (
    <header className="flex flex-wrap items-end justify-between gap-x-8 gap-y-3 border-b-2 border-ink pb-3">
      <div>
        <h1 className="font-chart text-title font-bold italic">{t('app.title')}</h1>
        {periodName ? <p className="text-ink-soft">{t('board.period', periodName)}</p> : null}
      </div>
      <div className="flex flex-wrap gap-3">
        <Button tone="quiet" onClick={onEarlier} disabled={!periodName}>
          {t('board.earlier')}
        </Button>
        <Button tone="quiet" onClick={onLater} disabled={!periodName}>
          {t('board.later')}
        </Button>
        <Button onClick={dayPlan.onPlan} disabled={!board || !dayPlan.canPlan}>
          {t('dayPlan.open')}
        </Button>
      </div>
    </header>
  );
}

function NoticesView({ isLoading, hasFailed, dayPlan, onRetry }: BoardBehavior) {
  const { t } = useTranslation();
  return (
    <>
      {isLoading ? <Notice tone="progress">{t('board.loading')}</Notice> : null}
      {hasFailed ? (
        <Notice tone="problem">
          <div className="flex flex-wrap items-center justify-between gap-3">
            <p>{t('board.failed')}</p>
            <Button tone="quiet" onClick={onRetry}>
              {t('board.retry')}
            </Button>
          </div>
        </Notice>
      ) : null}
      {dayPlan.isPlanning ? <Notice tone="progress">{t('dayPlan.planning')}</Notice> : null}
      {dayPlan.problem ? <Notice tone="problem">{t(`dayPlan.${dayPlan.problem}`)}</Notice> : null}
    </>
  );
}

function HarbourView(behavior: BoardBehavior & { board: NonNullable<BoardBehavior['board']> }) {
  const { t } = useTranslation();
  const { board, period, isChartReady, previews, waterSpans, waiting, replan, chosen, chosenId, dayPlan, onChoose } = behavior;
  return (
    <div className="grid gap-6 lg:grid-cols-[minmax(0,1fr)_20rem]">
      <div className="grid min-w-0 content-start gap-6">
        {isChartReady ? <Chart board={board} period={period} chosen={chosen} previews={previews} onChoose={onChoose} /> : null}
        {dayPlan.proposal ? <DayPlanView proposal={dayPlan.proposal} onAccept={dayPlan.onAccept} onDiscard={dayPlan.onDiscard} /> : null}
        {chosenId === undefined ? null : <PlanPanel key={chosenId} callId={chosenId} call={chosen} berths={board.berths} waterSpans={waterSpans} />}
      </div>
      <div className="grid min-w-0 content-start gap-6">
        <CallListView title={t('calls.replan')} calls={replan} chosenId={chosenId} onChoose={onChoose} />
        <CallListView title={t('calls.waiting')} calls={waiting} chosenId={chosenId} onChoose={onChoose} />
      </div>
    </div>
  );
}

export function BoardView(behavior: BoardBehavior) {
  const { board } = behavior;
  return (
    <div className="mx-auto grid max-w-[120rem] gap-4 p-4">
      <HeaderView {...behavior} />
      <main className="grid gap-4">
        <NoticesView {...behavior} />
        {board ? <HarbourView {...behavior} board={board} /> : null}
      </main>
    </div>
  );
}
