import { useTranslation } from 'react-i18next';
import { PERIOD } from '../api/queries';
import { CallListView } from '../calls/CallListView';
import { ChartView } from '../chart/ChartView';
import { DayPlanView } from '../dayPlan/DayPlanView';
import { PlanProblemView } from '../plan/PlanProblemView';
import { PlanView } from '../plan/PlanView';
import { Button } from '../shared/Button';
import { Notice } from '../shared/Notice';
import { formatMoment } from '../shared/time';
import './board.css';
import type { BoardBehavior } from './useBoardBehavior';

export function BoardView(board: BoardBehavior) {
  const { t } = useTranslation();
  return (
    <main className="board">
      <HeaderView {...board} />
      <div className="board-side">
        <DayPlanView {...board.dayPlan} />
        {board.chosen ? (
          <PlanView
            key={board.chosen.id}
            call={board.chosen}
            berths={board.berths}
            passable={board.chart?.passable?.spans ?? []}
            close={() => { board.choose(null); }}
            {...board.plan}
          />
        ) : (
          <PlanProblemView problem={board.plan.problem} />
        )}
        {board.chart ? (
          <>
            <CallListView title={t('calls.replan')} calls={board.toReplan} chosen={board.chosen} choose={board.choose} />
            <CallListView title={t('calls.waiting')} calls={board.waiting} chosen={board.chosen} choose={board.choose} />
          </>
        ) : null}
      </div>
      <div className="board-main">
        {board.isLoading ? <Notice tone="progress">{t('board.loading')}</Notice> : null}
        {board.hasFailed ? (
          <Notice tone="problem">
            <p className="mb-3">{t('board.failed')}</p>
            <Button tone="quiet" onClick={board.retry}>
              {t('board.retry')}
            </Button>
          </Notice>
        ) : null}
        {board.chart ? <ChartView chart={board.chart} choose={board.chooseById} /> : null}
      </div>
    </main>
  );
}

function HeaderView({ start, earlier, later, canPlanDay, dayPlan }: BoardBehavior) {
  const { t } = useTranslation();
  return (
    <header className="board-header">
      <h1 className="font-chart text-title">{t('app.title')}</h1>
      {start === null ? null : (
        <p className="font-chart text-lead">{t('board.period', { from: formatMoment(start), to: formatMoment(start + PERIOD) })}</p>
      )}
      <div className="flex flex-wrap gap-2">
        <Button tone="quiet" onClick={earlier} disabled={start === null}>
          {t('board.earlier')}
        </Button>
        <Button tone="quiet" onClick={later} disabled={start === null}>
          {t('board.later')}
        </Button>
        <Button onClick={dayPlan.planDay} disabled={!canPlanDay}>
          {t('dayPlan.open')}
        </Button>
      </div>
    </header>
  );
}
