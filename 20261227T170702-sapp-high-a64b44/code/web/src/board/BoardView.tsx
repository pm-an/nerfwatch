import { useTranslation } from 'react-i18next';
import { CallListView } from '../calls/CallListView';
import { ChartView } from '../chart/ChartView';
import { DayPlanView } from '../dayPlan/DayPlanView';
import { PlanPanel } from '../plan/PlanPanel';
import { Button } from '../shared/Button';
import { Notice } from '../shared/Notice';
import { formatTime } from '../shared/time';
import type { useBoardBehavior } from './useBoardBehavior';

type BoardViewProps = ReturnType<typeof useBoardBehavior>;

export function BoardView(props: BoardViewProps) {
  const { t } = useTranslation();
  const { status, board, chart, chosenCallId, choose, retry } = props;
  return (
    <main className="mx-auto grid max-w-[120rem] grid-cols-[minmax(0,1fr)] gap-4 p-3 sm:p-5">
      <BoardHeader {...props} />
      {status === 'loading' ? <Notice tone="progress">{t('board.loading')}</Notice> : null}
      {status === 'failed' ? (
        <div className="grid justify-items-start gap-3">
          <Notice tone="problem">{t('board.failed')}</Notice>
          <Button onClick={retry}>{t('board.retry')}</Button>
        </div>
      ) : null}
      {board && chart ? (
        <div className="grid grid-cols-[minmax(0,1fr)] items-start gap-5 lg:grid-cols-[minmax(0,1fr)_21rem]">
          <ChartView chart={chart} chosenCallId={chosenCallId} onChoose={choose} />
          <Desk {...props} board={board} />
        </div>
      ) : null}
    </main>
  );
}

function BoardHeader({ period, canMove, moveEarlier, moveLater }: BoardViewProps) {
  const { t } = useTranslation();
  return (
    <header className="flex flex-wrap items-end justify-between gap-x-6 gap-y-3 border-b-4 border-double border-ink pb-3">
      <h1 className="font-chart text-title leading-tight font-bold">{t('app.title')}</h1>
      <div role="group" aria-label={t('board.periodControls')} className="flex flex-wrap items-center gap-2">
        {period ? <p className="mr-2">{t('board.period', { from: formatTime(period.from), to: formatTime(period.to) })}</p> : null}
        <Button tone="quiet" onClick={moveEarlier} disabled={!canMove}>
          {t('board.earlier')}
        </Button>
        <Button tone="quiet" onClick={moveLater} disabled={!canMove}>
          {t('board.later')}
        </Button>
      </div>
    </header>
  );
}

/** Everything the planner works with beside the chart. */
function Desk(props: BoardViewProps & { board: NonNullable<BoardViewProps['board']> }) {
  const { t } = useTranslation();
  const { board, chosen, chosenCallId, choose, close, dayPlan, passable, waiting, toReplan } = props;
  return (
    <div className="grid grid-cols-[minmax(0,1fr)] gap-5">
      <div className="grid gap-3">
        <Button onClick={dayPlan.propose} disabled={!dayPlan.canPropose}>
          {t('dayPlan.open')}
        </Button>
        {dayPlan.isPlanning ? <Notice tone="progress">{t('dayPlan.planning')}</Notice> : null}
        {dayPlan.problem ? <Notice tone="problem">{t(`dayPlan.${dayPlan.problem}`)}</Notice> : null}
      </div>
      {dayPlan.proposal ? (
        <DayPlanView
          proposal={dayPlan.proposal}
          isSaving={dayPlan.isSaving}
          onAccept={dayPlan.accept}
          onDiscard={dayPlan.discard}
        />
      ) : null}
      {chosen ? <PlanPanel key={chosen.id} call={chosen} board={board} passable={passable} onClose={close} /> : null}
      {props.isChosenGone ? <Notice tone="problem">{t('plan.conflict')}</Notice> : null}
      {chosenCallId !== undefined && !chosen ? <Notice tone="progress">{t('plan.notInView')}</Notice> : null}
      <CallListView title={t('calls.waiting')} calls={waiting} chosenCallId={chosenCallId} onChoose={choose} />
      <CallListView title={t('calls.replan')} calls={toReplan} chosenCallId={chosenCallId} onChoose={choose} />
    </div>
  );
}
