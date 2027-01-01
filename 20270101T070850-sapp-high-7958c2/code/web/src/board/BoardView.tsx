import { useTranslation } from 'react-i18next';
import { CallListView } from '../calls/CallListView';
import { buildChart } from '../chart/chartModel';
import { HarbourChartView } from '../chart/HarbourChartView';
import { DayPlanView } from '../dayPlan/DayPlanView';
import type { useDayPlanBehavior } from '../dayPlan/useDayPlanBehavior';
import { PlanProblemView } from '../plan/PlanProblemView';
import { PlanView } from '../plan/PlanView';
import type { PlanBehavior } from '../plan/usePlanBehavior';
import { Button } from '../shared/Button';
import { Notice } from '../shared/Notice';
import { formatMoment } from '../shared/time';
import type { useBoardBehavior } from './useBoardBehavior';

interface BoardViewProps {
  board: ReturnType<typeof useBoardBehavior>;
  plan: PlanBehavior;
  dayPlan: ReturnType<typeof useDayPlanBehavior>;
}

export function BoardView({ board, plan, dayPlan }: BoardViewProps) {
  const { t } = useTranslation();
  const { period, selectedId } = board;
  const proposed = dayPlan.proposal?.stays ?? (plan.preview ? [plan.preview] : []);
  const chart = board.board && period && !board.isLoadingPeriod ? buildChart(board.board, period, proposed, board.selected) : null;
  const hasOpenCalls = board.waiting.length + board.toReplan.length > 0;
  const choose = (callId: string) => {
    plan.focusNext();
    board.choose(callId);
  };
  return (
    <main className="mx-auto grid max-w-480 grid-cols-[minmax(0,1fr)] gap-4 p-3 sm:p-6">
      <header className="flex flex-wrap items-end justify-between gap-x-6 gap-y-3 border-b-2 border-double border-ink pb-3">
        <div>
          <h1 className="font-chart text-title leading-tight">{t('app.title')}</h1>
          <p>{period ? t('board.period', { from: formatMoment(period.from), to: formatMoment(period.to) }) : null}</p>
        </div>
        <div className="flex flex-wrap gap-2">
          <Button tone="quiet" disabled={!period} onClick={board.showEarlier}>
            {t('board.earlier')}
          </Button>
          <Button tone="quiet" disabled={!period} onClick={board.showLater}>
            {t('board.later')}
          </Button>
          <Button disabled={!hasOpenCalls || dayPlan.isPlanning} onClick={dayPlan.open}>
            {t('dayPlan.open')}
          </Button>
        </div>
      </header>
      {board.isFailed ? (
        <Notice tone="problem">
          <p>{t('board.failed')}</p>
          <Button tone="quiet" className="mt-2" onClick={board.retry}>
            {t('board.retry')}
          </Button>
        </Notice>
      ) : null}
      {dayPlan.isPlanning ? <Notice tone="progress">{t('dayPlan.planning')}</Notice> : null}
      {dayPlan.problem ? <Notice tone="problem">{t(`dayPlan.${dayPlan.problem}`)}</Notice> : null}
      <div className="grid grid-cols-[minmax(0,1fr)] items-start gap-4 xl:grid-cols-[minmax(0,1fr)_20rem]">
        <div className="grid grid-cols-[minmax(0,1fr)] gap-4">
          {board.isFailed && !chart ? null : (
            <HarbourChartView chart={chart} selectedId={selectedId} onChoose={choose} regionRef={board.chartRef} />
          )}
          {dayPlan.proposal ? (
            <DayPlanView
              proposal={dayPlan.proposal}
              isSaving={dayPlan.isSaving}
              regionRef={dayPlan.regionRef}
              onAccept={dayPlan.accept}
              onDiscard={dayPlan.discard}
            />
          ) : null}
          {plan.call && plan.entry ? (
            <PlanView
              {...plan}
              call={plan.call}
              entry={plan.entry}
              onClose={() => {
                board.choose(undefined);
                board.focusChart();
              }}
            />
          ) : null}
          {board.board && selectedId !== undefined && !plan.call ? (
            <>
              {plan.problem ? <PlanProblemView problem={plan.problem} /> : null}
              <p>{t('plan.notOnBoard')}</p>
            </>
          ) : null}
        </div>
        {board.board ? (
          <div className="grid gap-6 md:grid-cols-2 xl:grid-cols-1">
            <CallListView title={t('calls.waiting')} calls={board.waiting} selectedId={selectedId} onChoose={choose} />
            <CallListView title={t('calls.replan')} calls={board.toReplan} selectedId={selectedId} onChoose={choose} />
          </div>
        ) : null}
      </div>
    </main>
  );
}
