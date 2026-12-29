import { useTranslation } from 'react-i18next';
import { CallListsView } from '../calls/CallListsView';
import { Chart } from '../chart/Chart';
import type { DayPlanBehavior } from '../dayPlan/useDayPlanBehavior';
import { DayPlanView } from '../dayPlan/DayPlanView';
import { PlanPanel } from '../plan/PlanPanel';
import { Button } from '../shared/Button';
import { Notice } from '../shared/Notice';
import { formatMoment } from '../time/time';
import type { BoardBehavior } from './useBoardBehavior';

interface BoardViewProps {
  behavior: BoardBehavior;
  dayPlan: DayPlanBehavior;
}

export function BoardView({ behavior, dayPlan }: BoardViewProps) {
  const { t } = useTranslation();
  const { board, period } = behavior;
  const openCalls = board?.calls.filter((call) => call.status === 'Waiting' || call.status === 'NeedsReplan') ?? [];
  return (
    <main className="mx-auto grid max-w-480 gap-5 p-4 sm:p-6">
      <header className="flex flex-wrap items-end justify-between gap-x-8 gap-y-3 border-b-2 border-double border-ink pb-4">
        <div>
          <h1 className="font-chart text-title">{t('app.title')}</h1>
          {period ? <p className="text-ink-soft">{t('board.period', { from: formatMoment(period.start), to: formatMoment(period.end) })}</p> : null}
        </div>
        <div className="flex flex-wrap gap-2">
          <div role="group" aria-label={t('board.move')} className="flex gap-2">
            <Button tone="quiet" disabled={!period} onClick={behavior.moveEarlier}>
              {t('board.earlier')}
            </Button>
            <Button tone="quiet" disabled={!period} onClick={behavior.moveLater}>
              {t('board.later')}
            </Button>
          </div>
          <Button disabled={openCalls.length === 0 || dayPlan.isPlanning} onClick={dayPlan.propose}>
            {t('dayPlan.open')}
          </Button>
        </div>
      </header>

      {behavior.isLoading ? <Notice tone="progress">{t('board.loading')}</Notice> : null}
      {behavior.hasFailed ? (
        <Notice tone="problem">
          <p>{t('board.failed')}</p>
          <Button tone="quiet" className="mt-2" onClick={behavior.retry}>
            {t('board.retry')}
          </Button>
        </Notice>
      ) : null}

      {board && period ? (
        <div className="grid items-start gap-6 lg:grid-cols-[minmax(0,1fr)_22rem]">
          <Chart
            board={board}
            period={period}
            now={behavior.now}
            chosenCall={behavior.chosenCall}
            proposal={dayPlan.proposal}
            onChoose={behavior.choose}
          />
          <div className="grid min-w-0 gap-6">
            <DayPlanView behavior={dayPlan} calls={board.calls} />
            {behavior.chosenId === undefined ? null : (
              <PlanPanel key={behavior.chosenId} call={behavior.chosenCall} board={board} period={period} onClose={behavior.closeCall} />
            )}
            <CallListsView calls={openCalls} chosenId={behavior.chosenId} onChoose={behavior.choose} />
          </div>
        </div>
      ) : null}
    </main>
  );
}
