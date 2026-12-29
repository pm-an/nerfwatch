import { useTranslation } from 'react-i18next';
import { CallListView } from '../calls/CallListView';
import { Chart } from '../chart/Chart';
import { DayPlanView } from '../dayPlan/DayPlanView';
import { PlanPanel } from '../plan/PlanPanel';
import { Button } from '../shared/Button';
import { Notice } from '../shared/Notice';
import { formatTime } from '../time/time';
import type { BoardModel } from './useBoardBehavior';

export function BoardView({ model }: { model: BoardModel }) {
  const { t } = useTranslation();
  const { board, period, dayPlan } = model;
  return (
    <main className="mx-auto grid max-w-[120rem] gap-4 p-4 lg:px-8">
      <HeaderView model={model} />
      <div className="grid gap-2">
        {model.isLoading && !model.hasFailed ? <Notice tone="progress">{t('board.loading')}</Notice> : null}
        {model.hasFailed ? (
          <Notice tone="problem">
            <div className="flex flex-wrap items-center justify-between gap-3">
              {t('board.failed')}
              <Button tone="quiet" onClick={model.retry}>
                {t('board.retry')}
              </Button>
            </div>
          </Notice>
        ) : null}
        {dayPlan.isPlanning ? <Notice tone="progress">{t('dayPlan.planning')}</Notice> : null}
        {dayPlan.failureKey ? <Notice tone="problem">{t(dayPlan.failureKey)}</Notice> : null}
      </div>
      {board && period ? (
        <div className="grid items-start gap-6 xl:grid-cols-[minmax(0,1fr)_22rem]">
          <Chart board={board} period={period} stays={model.stays} chosen={model.chosen} now={model.loadedAt} onChoose={model.choose} />
          <div className="grid min-w-0 gap-6">
            {dayPlan.proposal ? (
              <DayPlanView proposal={dayPlan.proposal} isSaving={dayPlan.isSaving} onAccept={dayPlan.accept} onDiscard={dayPlan.discard} />
            ) : null}
            {model.chosen ? (
              <PlanPanel key={model.chosen.id} board={board} period={period} call={model.chosen} onClose={model.close} />
            ) : null}
            {model.isChoiceOutOfView ? <p>{t('plan.notInView')}</p> : null}
            <CallListView title={t('calls.replan')} calls={model.toReplan} chosenId={model.chosen?.id} onChoose={model.choose} />
            <CallListView title={t('calls.waiting')} calls={model.waiting} chosenId={model.chosen?.id} onChoose={model.choose} />
          </div>
        </div>
      ) : null}
    </main>
  );
}

function HeaderView({ model }: { model: BoardModel }) {
  const { t } = useTranslation();
  const { period, dayPlan } = model;
  return (
    <header className="flex flex-wrap items-end justify-between gap-x-6 gap-y-3 border-b-2 border-ink pb-3">
      <div>
        <h1 className="font-chart text-title font-semibold">{t('app.title')}</h1>
        {period ? <p>{t('board.period', { from: formatTime(period.from), to: formatTime(period.to) })}</p> : null}
      </div>
      <div className="flex flex-wrap gap-3">
        <Button tone="quiet" disabled={!period} onClick={model.showEarlier}>
          {t('board.earlier')}
        </Button>
        <Button tone="quiet" disabled={!period} onClick={model.showLater}>
          {t('board.later')}
        </Button>
        <Button disabled={!model.canPlanDay} onClick={dayPlan.plan}>
          {t('dayPlan.open')}
        </Button>
      </div>
    </header>
  );
}
