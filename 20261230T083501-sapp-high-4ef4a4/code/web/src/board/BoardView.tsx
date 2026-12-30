import { useTranslation } from 'react-i18next';
import type { Board } from '../api/client';
import { CallListView } from '../calls/CallListView';
import { HarbourChart } from '../chart/HarbourChart';
import { DayPlanView } from '../dayPlan/DayPlanView';
import type { Period } from '../harbour/period';
import { PlanPanel } from '../plan/PlanPanel';
import { Button } from '../shared/Button';
import { Notice } from '../shared/Notice';
import { formatTime } from '../shared/time';
import { LegendView } from './LegendView';
import type { BoardProps, Saved } from './useBoardBehavior';

export function BoardView(props: BoardProps) {
  const { t } = useTranslation();
  const { board, period, chosen, proposed, isLoading, hasFailed, onRetry, onChoose } = props;
  return (
    <main className="mx-auto grid max-w-[120rem] gap-4 p-3 sm:p-6">
      <HeaderView {...props} />
      {isLoading ? <Notice tone="progress">{t('board.loading')}</Notice> : null}
      {hasFailed ? (
        <Notice tone="problem">
          <p className="mb-2">{t('board.failed')}</p>
          <Button onClick={onRetry}>{t('board.retry')}</Button>
        </Notice>
      ) : null}
      {board && period ? (
        <div className="grid items-start gap-6 xl:grid-cols-[minmax(0,1fr)_22rem]">
          <div className="grid min-w-0 gap-3">
            <HarbourChart board={board} period={period} chosen={chosen} proposed={proposed} onChoose={onChoose} />
            <LegendView />
          </div>
          <DeskView {...props} board={board} period={period} />
        </div>
      ) : null}
    </main>
  );
}

function HeaderView({ period, dayPlan, onMove }: BoardProps) {
  const { t } = useTranslation();
  return (
    <header className="flex flex-wrap items-end justify-between gap-x-6 gap-y-3">
      <div>
        <h1 className="font-chart text-title">{t('app.title')}</h1>
        {period ? <p>{t('board.period', { from: formatTime(period.from), to: formatTime(period.to), year: new Date(period.to).getUTCFullYear() })}</p> : null}
      </div>
      <div className="flex flex-wrap gap-2">
        <Button
          tone="quiet"
          disabled={!period}
          onClick={() => {
            onMove(-1);
          }}
        >
          {t('board.earlier')}
        </Button>
        <Button
          tone="quiet"
          disabled={!period}
          onClick={() => {
            onMove(1);
          }}
        >
          {t('board.later')}
        </Button>
        <Button disabled={!dayPlan.canAsk} onClick={dayPlan.onAsk}>
          {t('dayPlan.open')}
        </Button>
      </div>
    </header>
  );
}

type DeskProps = BoardProps & { board: Board; period: Period };

function DeskView(props: DeskProps) {
  const { t } = useTranslation();
  const { board, period, chosenId, dayPlan, saved, deskRef, waiting, replan, onChoose, onPlanned } = props;
  return (
    <div ref={deskRef} tabIndex={-1} className="grid min-w-0 gap-5">
      {dayPlan.isAsking ? <Notice tone="progress">{t('dayPlan.planning')}</Notice> : null}
      {dayPlan.failure ? <Notice tone="problem">{t(`dayPlan.${dayPlan.failure}`)}</Notice> : null}
      {saved ? <SavedView saved={saved} /> : null}
      {dayPlan.isOpen ? <DayPlanView {...dayPlan} /> : null}
      {chosenId === undefined ? null : (
        <PlanPanel key={chosenId} callId={chosenId} board={board} period={period} onPlanned={onPlanned} />
      )}
      <CallListView title={t('calls.waiting')} calls={waiting} chosenId={chosenId} onChoose={onChoose} />
      <CallListView title={t('calls.replan')} calls={replan} chosenId={chosenId} onChoose={onChoose} />
    </div>
  );
}

function SavedView({ saved }: { saved: Saved }) {
  const { t } = useTranslation();
  if (saved.kind === 'day') {
    return <Notice tone="progress">{t('dayPlan.saved', { count: saved.count })}</Notice>;
  }
  const { vesselName, plannedBerth, plannedArrival } = saved.call;
  const arrival = formatTime(Date.parse(plannedArrival ?? ''));
  return <Notice tone="progress">{t('plan.saved', { vessel: vesselName, berth: plannedBerth, arrival })}</Notice>;
}
