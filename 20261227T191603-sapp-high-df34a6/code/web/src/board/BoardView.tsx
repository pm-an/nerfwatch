import { useTranslation } from 'react-i18next';
import { CallListView } from '../calls/CallListView';
import { HarbourChart } from '../chart/HarbourChart';
import { DayPlanView } from '../dayPlan/DayPlanView';
import type { DayPlanBehavior } from '../dayPlan/useDayPlanBehavior';
import { PlanPanel } from '../plan/PlanPanel';
import { Button } from '../shared/Button';
import { FocusKeeper } from '../shared/FocusKeeper';
import { Notice } from '../shared/Notice';
import { momentText } from '../shared/time';
import type { BoardBehavior } from './useBoardBehavior';

interface BoardViewProps {
  board: BoardBehavior;
  dayPlan: DayPlanBehavior;
}

function Header({ board, dayPlan }: BoardViewProps) {
  const { t } = useTranslation();
  const { from, to } = board.period;
  return (
    <header className="flex flex-wrap items-end justify-between gap-x-8 gap-y-3 border-b-4 border-double border-ink pb-3">
      <div>
        <h1 tabIndex={-1} className="w-fit font-chart text-title">{t('app.title')}</h1>
        {board.isStartKnown ? (
          <p className="text-ink-soft">{t('board.period', { from: momentText(from), to: momentText(to) })}</p>
        ) : null}
      </div>
      <div className="flex flex-wrap gap-2">
        <Button tone="quiet" disabled={!board.isStartKnown} onClick={board.earlier}>
          {t('board.earlier')}
        </Button>
        <Button tone="quiet" disabled={!board.isStartKnown} onClick={board.later}>
          {t('board.later')}
        </Button>
        <Button
          className="aria-disabled:opacity-60"
          disabled={!dayPlan.canPropose}
          aria-disabled={dayPlan.isPlanning}
          onClick={dayPlan.propose}
        >
          {t('dayPlan.open')}
        </Button>
      </div>
    </header>
  );
}

function Messages({ board, dayPlan }: BoardViewProps) {
  const { t } = useTranslation();
  return (
    <div className="grid gap-2 empty:hidden">
      {board.isLoading ? <Notice tone="progress">{t('board.loading')}</Notice> : null}
      {board.hasFailed ? (
        <FocusKeeper returnsTo="title">
          <Notice tone="problem">
            <p>{t('board.failed')}</p>
            <Button tone="quiet" className="mt-2" onClick={board.retry}>
              {t('board.retry')}
            </Button>
          </Notice>
        </FocusKeeper>
      ) : null}
      {board.lostCall ? <Notice tone="problem">{t('plan.conflict')}</Notice> : null}
      {dayPlan.isPlanning ? <Notice tone="progress">{t('dayPlan.planning')}</Notice> : null}
      {dayPlan.alert ? <Notice tone="problem">{t(`dayPlan.${dayPlan.alert}`)}</Notice> : null}
    </div>
  );
}

function Side({ board, dayPlan }: BoardViewProps) {
  const { t } = useTranslation();
  const { data, chosen, waiting, replan, choose } = board;
  return (
    <div className="grid min-w-0 content-start gap-6">
      {dayPlan.proposal ? (
        <FocusKeeper returnsTo="title">
          <DayPlanView {...dayPlan} proposal={dayPlan.proposal} />
        </FocusKeeper>
      ) : null}
      {data && chosen ? (
        <FocusKeeper key={chosen.id} returnsTo="opener">
          <PlanPanel
            call={chosen}
            board={data}
            period={board.period}
            takesFocus={board.wasClicked}
            onLost={board.loseCall}
            onClose={board.close}
          />
        </FocusKeeper>
      ) : null}
      <CallListView title={t('calls.replan')} calls={replan} chosenId={chosen?.id} onChoose={choose} />
      <CallListView title={t('calls.waiting')} calls={waiting} chosenId={chosen?.id} onChoose={choose} />
    </div>
  );
}

export function BoardView({ board, dayPlan }: BoardViewProps) {
  return (
    <main className="mx-auto grid max-w-[120rem] gap-4 p-4 lg:px-8">
      <Header board={board} dayPlan={dayPlan} />
      <Messages board={board} dayPlan={dayPlan} />
      {board.data ? (
        <div className="grid grid-cols-[minmax(0,1fr)] gap-6 lg:grid-cols-[minmax(0,1fr)_22rem]">
          <div className="min-w-0">
            <HarbourChart
              board={board.data}
              period={board.period}
              chosen={board.chosen}
              proposed={dayPlan.proposal?.ships ?? null}
              onChoose={board.choose}
            />
          </div>
          <Side board={board} dayPlan={dayPlan} />
        </div>
      ) : null}
    </main>
  );
}
