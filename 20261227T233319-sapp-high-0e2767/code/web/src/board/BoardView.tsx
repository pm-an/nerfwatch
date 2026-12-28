import { useTranslation } from 'react-i18next';
import { CallListView } from '../calls/CallListView';
import { ChartView } from '../chart/ChartView';
import { DayPlanView } from '../dayplan/DayPlanView';
import { PlanPanel } from '../plan/PlanPanel';
import { Button } from '../shared/Button';
import { Notice } from '../shared/Notice';
import { formatMoment } from '../shared/time';
import './board.css';
import type { useBoardBehavior } from './useBoardBehavior';

type BoardViewProps = ReturnType<typeof useBoardBehavior>;
type Harbour = NonNullable<BoardViewProps['harbour']>;

export function BoardView(board: BoardViewProps) {
  const { t } = useTranslation();
  const { harbour } = board;
  return (
    <main className="mx-auto grid max-w-[120rem] grid-cols-[minmax(0,1fr)] gap-4 p-3 sm:p-6">
      <header className="flex flex-wrap items-end justify-between gap-x-6 gap-y-3">
        <h1 className="font-chart text-title leading-tight">{t('app.title')}</h1>
        {harbour ? <ToolbarView board={board} harbour={harbour} /> : null}
      </header>
      {board.hasFailed ? (
        <Notice tone="problem">
          <p>{t('board.failed')}</p>
          <Button tone="quiet" className="mt-2" onClick={board.retry}>
            {t('board.retry')}
          </Button>
        </Notice>
      ) : null}
      {board.isLoading ? <Notice tone="progress">{t('board.loading')}</Notice> : null}
      {harbour ? (
        <div className="grid grid-cols-[minmax(0,1fr)] items-start gap-6 lg:grid-cols-[minmax(0,1fr)_22rem]">
          <ChartView chart={harbour.chart} chosenId={board.chosenId} chartRef={board.chartRef} onChoose={board.choose} />
          <SidebarView board={board} harbour={harbour} />
        </div>
      ) : null}
    </main>
  );
}

function ToolbarView({ board, harbour }: { board: BoardViewProps; harbour: Harbour }) {
  const { t } = useTranslation();
  return (
    <div className="flex flex-wrap items-center gap-2">
      <p className="mr-2 w-full font-chart sm:w-auto">
        {t('board.period', { from: formatMoment(harbour.period.from), to: formatMoment(harbour.period.to) })}
      </p>
      <Button tone="quiet" onClick={board.showEarlier}>
        {t('board.earlier')}
      </Button>
      <Button tone="quiet" onClick={board.showLater}>
        {t('board.later')}
      </Button>
      <Button disabled={!harbour.canPlanDay} aria-disabled={board.dayPlan.isPlanning} onClick={board.dayPlan.open}>
        {t('dayPlan.open')}
      </Button>
    </div>
  );
}

function SidebarView({ board, harbour }: { board: BoardViewProps; harbour: Harbour }) {
  const { t } = useTranslation();
  const { dayPlan } = board;
  return (
    <div className="grid min-w-0 grid-cols-[minmax(0,1fr)] gap-6">
      {dayPlan.problem ? <Notice tone="problem">{t(`dayPlan.${dayPlan.problem}`)}</Notice> : null}
      {dayPlan.isPlanning ? <Notice tone="progress">{t('dayPlan.planning')}</Notice> : null}
      {harbour.proposed ? (
        <DayPlanView
          stays={harbour.proposed.stays}
          leftOut={harbour.proposed.leftOut}
          isSaving={dayPlan.isSaving}
          onAccept={dayPlan.accept}
          onDiscard={dayPlan.discard}
        />
      ) : null}
      {board.chosenId ? (
        <PlanPanel
          key={board.chosenId}
          callId={board.chosenId}
          call={harbour.chosen}
          berths={harbour.berths}
          openWater={harbour.chart.open}
          onClose={board.closePlan}
        />
      ) : null}
      <CallListView title={t('calls.waiting')} calls={harbour.waiting} chosenId={board.chosenId} onChoose={board.choose} />
      <CallListView title={t('calls.replan')} calls={harbour.toReplan} chosenId={board.chosenId} onChoose={board.choose} />
    </div>
  );
}
