import { useTranslation } from 'react-i18next';
import { CallListsView } from '../calls/CallListsView';
import { Chart } from '../chart/Chart';
import { DayPlanView } from '../dayplan/DayPlanView';
import { PlanPanel } from '../plan/PlanPanel';
import { Button } from '../shared/Button';
import { planDayId } from '../shared/focus';
import { Notice } from '../shared/Notice';
import { formatMoment, PERIOD } from '../time';
import type { BoardPageModel } from './useBoardPageBehavior';

function HeaderView({ from, waiting, replan, dayPlan, earlier, later }: BoardPageModel) {
  const { t } = useTranslation();
  return (
    <header className="flex flex-wrap items-center justify-between gap-3 border-b-4 border-double border-ink pb-3">
      <div>
        <h1 className="font-chart text-title leading-tight font-semibold tracking-wide">{t('app.title')}</h1>
        {from === null ? null : (
          <p className="text-note text-ink-soft">{t('board.period', { from: formatMoment(from), to: formatMoment(from + PERIOD) })}</p>
        )}
      </div>
      <div className="flex flex-wrap gap-2">
        <Button tone="quiet" onClick={earlier} disabled={from === null}>{t('board.earlier')}</Button>
        <Button tone="quiet" onClick={later} disabled={from === null}>{t('board.later')}</Button>
        <Button id={planDayId} onClick={dayPlan.open} disabled={dayPlan.planning || waiting.length + replan.length === 0}>
          {t('dayPlan.open')}
        </Button>
      </div>
    </header>
  );
}

export function BoardPageView(model: BoardPageModel) {
  const { t } = useTranslation();
  const { board, from, selection, dayPlan } = model;
  return (
    <main className="mx-auto grid max-w-[120rem] grid-cols-[minmax(0,1fr)] gap-4 p-3 sm:p-5">
      <HeaderView {...model} />
      {model.loading ? <Notice tone="progress">{t('board.loading')}</Notice> : null}
      {model.failed ? (
        <Notice tone="problem">
          <p className="mb-2">{t('board.failed')}</p>
          <Button tone="quiet" onClick={model.retry}>{t('board.retry')}</Button>
        </Notice>
      ) : null}
      {board && from !== null ? (
        <div className="grid grid-cols-[minmax(0,1fr)] items-start gap-4 lg:grid-cols-[minmax(0,1fr)_22rem]">
          <Chart board={board} from={from} selectedId={selection.selectedId} proposed={dayPlan.proposal?.stays ?? []} onSelect={selection.select} />
          <div className="grid grid-cols-[minmax(0,1fr)] gap-4">
            <DayPlanView dayPlan={dayPlan} />
            {selection.selectedId === undefined ? null : (
              <PlanPanel key={selection.selectedId} board={board} from={from} callId={selection.selectedId} onClose={selection.close} />
            )}
            <CallListsView waiting={model.waiting} replan={model.replan} selectedId={selection.selectedId} onSelect={selection.select} />
          </div>
        </div>
      ) : null}
    </main>
  );
}
