import type { ReactNode } from 'react';
import { useTranslation } from 'react-i18next';
import { CallListView } from '../calls/CallListView';
import { ChartView } from '../chart/ChartView';
import type { ChartModel } from '../chart/model';
import { DayPlanView } from '../dayplan/DayPlanView';
import type { useDayPlanBehavior } from '../dayplan/useDayPlanBehavior';
import { Button } from '../shared/Button';
import { Notice } from '../shared/Notice';
import { formatMoment, PERIOD_MS } from '../shared/time';
import type { useBoardBehavior } from './useBoardBehavior';

interface BoardViewProps {
  board: ReturnType<typeof useBoardBehavior>;
  dayPlan: ReturnType<typeof useDayPlanBehavior>;
  chart: ChartModel | null;
  planPanel: ReactNode;
}

function HeaderView({ board, dayPlan }: Pick<BoardViewProps, 'board' | 'dayPlan'>) {
  const { t } = useTranslation();
  const nothingToPlan = board.waiting.length + board.replan.length === 0;
  return (
    <header className="flex flex-wrap items-center gap-3 border-b-4 border-double border-ink pb-3">
      <h1 className="mr-auto font-chart text-title font-bold">{t('app.title')}</h1>
      {board.start === undefined ? null : (
        <p className="font-chart">{t('board.period', { from: formatMoment(board.start), to: formatMoment(board.start + PERIOD_MS) })}</p>
      )}
      <div className="flex flex-wrap gap-2">
        <Button tone="quiet" onClick={board.earlier}>{t('board.earlier')}</Button>
        <Button tone="quiet" onClick={board.later}>{t('board.later')}</Button>
        <Button onClick={dayPlan.open} disabled={nothingToPlan || dayPlan.planning}>{t('dayPlan.open')}</Button>
      </div>
    </header>
  );
}

function StatusView({ board, dayPlan }: Pick<BoardViewProps, 'board' | 'dayPlan'>) {
  const { t } = useTranslation();
  return (
    <>
      {board.failed ? (
        <Notice tone="problem">
          <p>{t('board.failed')}</p>
          <Button tone="quiet" onClick={board.retry}>{t('board.retry')}</Button>
        </Notice>
      ) : null}
      {board.loading ? <Notice tone="progress">{t('board.loading')}</Notice> : null}
      {dayPlan.planning ? <Notice tone="progress">{t('dayPlan.planning')}</Notice> : null}
      {dayPlan.problem ? <Notice tone="problem">{t(`dayPlan.${dayPlan.problem}`)}</Notice> : null}
    </>
  );
}

export function BoardView({ board, dayPlan, chart, planPanel }: BoardViewProps) {
  const { t } = useTranslation();
  const selectedId = board.selected?.id;
  return (
    <div className="mx-auto grid grid-cols-[minmax(0,1fr)] gap-4 p-3 sm:p-6">
      <HeaderView board={board} dayPlan={dayPlan} />
      <main className="grid grid-cols-[minmax(0,1fr)] gap-4">
        <StatusView board={board} dayPlan={dayPlan} />
        {chart ? (
          <div className="grid grid-cols-[minmax(0,1fr)] items-start gap-4 lg:grid-cols-[minmax(0,1fr)_22rem]">
            <ChartView chart={chart} selectedId={selectedId} onChoose={board.choose} />
            <div className="grid grid-cols-[minmax(0,1fr)] gap-4">
              {planPanel}
              {dayPlan.proposal ? <DayPlanView proposal={dayPlan.proposal} dayPlan={dayPlan} /> : null}
              <CallListView title={t('calls.waiting')} calls={board.waiting} selectedId={selectedId} onChoose={board.choose} />
              <CallListView title={t('calls.replan')} calls={board.replan} selectedId={selectedId} onChoose={board.choose} />
            </div>
          </div>
        ) : null}
      </main>
    </div>
  );
}
