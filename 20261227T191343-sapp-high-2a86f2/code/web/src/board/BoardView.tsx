import { useTranslation } from 'react-i18next';
import { CallListView } from '../calls/CallListView';
import { ChartPanel } from '../chart/ChartPanel';
import { DayPlanView } from '../day-plan/DayPlanView';
import { PlanPanel } from '../plan/PlanPanel';
import { Button } from '../shared/Button';
import { Notice } from '../shared/Notice';
import { formatDate, periodEnd } from '../shared/time';
import type { BoardViewProps } from './useBoardBehavior';

function HeaderView({ from, dayPlan, showEarlier, showLater }: BoardViewProps) {
  const { t } = useTranslation();
  const { openButton, canPropose, propose } = dayPlan;
  return (
    <header className="flex flex-wrap items-end justify-between gap-x-8 gap-y-3 border-b-2 border-ink pb-3">
      <div>
        <h1 className="font-chart text-title leading-tight">{t('app.title')}</h1>
        <p className="min-h-6 text-ink-soft">
          {from === undefined ? null : t('board.period', { from: formatDate(from), to: formatDate(periodEnd(from)) })}
        </p>
      </div>
      <div className="flex flex-wrap gap-2">
        <Button tone="quiet" disabled={from === undefined} onClick={showEarlier}>
          {t('board.earlier')}
        </Button>
        <Button tone="quiet" disabled={from === undefined} onClick={showLater}>
          {t('board.later')}
        </Button>
        <Button ref={openButton} disabled={!canPropose} onClick={propose}>
          {t('dayPlan.open')}
        </Button>
      </div>
    </header>
  );
}

function MessagesView({ isLoading, isFailed, retry, dayPlan }: BoardViewProps) {
  const { t } = useTranslation();
  return (
    <>
      {isLoading ? <Notice tone="progress">{t('board.loading')}</Notice> : null}
      {isFailed ? (
        <div className="grid justify-items-start gap-3">
          <Notice tone="problem">{t('board.failed')}</Notice>
          <Button tone="quiet" onClick={retry}>
            {t('board.retry')}
          </Button>
        </div>
      ) : null}
      {dayPlan.isPlanning ? <Notice tone="progress">{t('dayPlan.planning')}</Notice> : null}
      {dayPlan.problem ? <Notice tone="problem">{t(`dayPlan.${dayPlan.problem}`)}</Notice> : null}
    </>
  );
}

export function BoardView(view: BoardViewProps) {
  const { t } = useTranslation();
  const { from, board, call, dayPlan, proposed, waiting, toReplan } = view;
  const lists = [
    { title: t('calls.waiting'), calls: waiting },
    { title: t('calls.replan'), calls: toReplan },
  ];
  return (
    <main className="mx-auto grid max-w-[120rem] gap-4 p-3 sm:p-6">
      <HeaderView {...view} />
      <MessagesView {...view} />
      {board && from !== undefined ? (
        <div className="grid items-start gap-6 lg:grid-cols-[minmax(0,1fr)_20rem]">
          <div className="grid min-w-0 gap-6">
            <ChartPanel board={board} from={from} chosen={call.chosen} proposed={proposed} choose={call.choose} />
            <DayPlanView {...dayPlan} />
            {call.chosenId === undefined ? null : (
              <PlanPanel
                key={call.chosenId}
                callId={call.chosenId}
                call={call.chosen}
                board={board}
                from={from}
                isOpenedByPlanner={call.isChosenHere}
                remember={call.remember}
                close={call.close}
              />
            )}
          </div>
          <aside aria-label={t('calls.side')} className="grid min-w-0 gap-6 sm:grid-cols-2 lg:grid-cols-1">
            {lists.map(({ title, calls }) => (
              <CallListView key={title} title={title} calls={calls} chosenId={call.chosenId} choose={call.choose} />
            ))}
          </aside>
        </div>
      ) : null}
    </main>
  );
}
