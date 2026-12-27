import { useTranslation } from 'react-i18next';
import type { CallResponse } from '../api/schema';
import { CallListView } from '../calls/CallListView';
import { HarbourChart } from '../chart/HarbourChart';
import { DayPlanPanel } from '../dayPlan/DayPlanPanel';
import type { DayPlanBehavior } from '../dayPlan/useDayPlanBehavior';
import { PlanPanel } from '../plan/PlanPanel';
import { Button } from '../shared/Button';
import { Notice } from '../shared/Notice';
import { formatMoment } from '../time/time';
import type { BoardBehavior } from './useBoardBehavior';

type BoardViewProps = BoardBehavior & { dayPlan: DayPlanBehavior };

function HeaderView({ period, moveEarlier, moveLater, dayPlan }: BoardViewProps) {
  const { t } = useTranslation();
  return (
    <header className="flex flex-wrap items-end justify-between gap-x-8 gap-y-4 border-b-4 border-double border-ink pb-4">
      <div>
        <h1 className="font-chart text-title leading-tight">{t('app.title')}</h1>
        <p className="text-ink-soft">{t('app.purpose')}</p>
      </div>
      <div className="flex flex-wrap items-center gap-3">
        <div role="group" aria-label={t('board.periodControls')} className="flex flex-wrap items-center gap-3">
          <Button tone="quiet" disabled={period === null} onClick={moveEarlier}>{t('board.earlier')}</Button>
          <Button tone="quiet" disabled={period === null} onClick={moveLater}>{t('board.later')}</Button>
          {period ? <p>{t('board.period', { from: formatMoment(period.from), to: formatMoment(period.to) })}</p> : null}
        </div>
        <Button disabled={!dayPlan.canPlan} onClick={dayPlan.ask}>{t('dayPlan.open')}</Button>
      </div>
    </header>
  );
}

function ChartAreaView({ board, period, isCurrent, isLoading, hasFailed, loadedAt, retry, chosen, dayPlan }: BoardViewProps) {
  const { t } = useTranslation();
  return (
    <div className="grid min-w-0 grid-cols-1 gap-4 lg:sticky lg:top-5">
      {hasFailed ? (
        <Notice tone="problem">
          <p className="mb-2">{t('board.failed')}</p>
          <Button tone="quiet" onClick={retry}>{t('board.retry')}</Button>
        </Notice>
      ) : null}
      {isLoading ? <Notice tone="progress">{t('board.loading')}</Notice> : null}
      {board && period && isCurrent ? (
        <HarbourChart board={board} period={period} loadedAt={loadedAt} chosen={chosen.call} proposal={dayPlan.proposal?.stays} onChoose={chosen.choose} />
      ) : null}
    </div>
  );
}

function PanelsView({ board, period, chosen, dayPlan }: BoardViewProps) {
  const { t } = useTranslation();
  return (
    <>
      {dayPlan.isPlanning ? <Notice tone="progress">{t('dayPlan.planning')}</Notice> : null}
      {dayPlan.notice ? <Notice tone="problem">{t(`dayPlan.${dayPlan.notice}`)}</Notice> : null}
      {dayPlan.proposal ? <DayPlanPanel dayPlan={dayPlan} /> : null}
      {board && period && chosen.call ? (
        <PlanPanel key={chosen.call.id} call={chosen.call} board={board} period={period} onClose={chosen.close} />
      ) : null}
      {chosen.isMissing && !chosen.call ? (
        <Notice tone={chosen.wasTakenAway ? 'problem' : 'progress'}>
          {chosen.wasTakenAway ? <p>{t('plan.conflict')}</p> : null}
          <p className="mb-2">{t('plan.missing')}</p>
          <Button tone="quiet" onClick={chosen.close}>{t('plan.close')}</Button>
        </Notice>
      ) : null}
    </>
  );
}

export function BoardView(props: BoardViewProps) {
  const { t } = useTranslation();
  const { board, chosen } = props;
  const having = (status: CallResponse['status']) => board?.calls.filter((call) => call.status === status) ?? [];
  return (
    <main className="mx-auto grid max-w-[120rem] grid-cols-1 gap-6 px-4 py-5 sm:px-6">
      <HeaderView {...props} />
      <div className="grid grid-cols-1 items-start gap-6 lg:grid-cols-[minmax(0,1fr)_22rem]">
        <ChartAreaView {...props} />
        <div className="grid min-w-0 grid-cols-1 gap-6">
          <PanelsView {...props} />
          {board ? (
            <>
              <CallListView title={t('calls.replan')} tone="problem" calls={having('NeedsReplan')} chosenId={chosen.callId} onChoose={chosen.choose} />
              <CallListView title={t('calls.waiting')} tone="calm" calls={having('Waiting')} chosenId={chosen.callId} onChoose={chosen.choose} />
            </>
          ) : null}
        </div>
      </div>
    </main>
  );
}
