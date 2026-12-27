import { useTranslation } from 'react-i18next';
import { CallListView } from '../calls/CallListView';
import { ChartView } from '../chart/ChartView';
import type { Bar } from '../chart/layout';
import { DayPlanView } from '../dayPlan/DayPlanView';
import type { DayPlanBehavior } from '../dayPlan/useDayPlanBehavior';
import { PlanPanel } from '../plan/PlanPanel';
import { Button } from '../shared/Button';
import { Notice } from '../shared/Notice';
import { formatMoment } from '../time';
import type { BoardBehavior } from './useBoardBehavior';

interface BoardViewProps {
  harbour: BoardBehavior;
  dayPlan: DayPlanBehavior;
  bars: readonly Bar[];
}

type PartProps = Omit<BoardViewProps, 'bars'>;

function ToolbarView({ harbour, dayPlan }: PartProps) {
  const { t } = useTranslation();
  const nothingToPlan = harbour.waiting.length + harbour.replan.length === 0;
  return (
    <header className="flex flex-wrap items-end justify-between gap-3 border-b-4 border-double border-ink pb-3">
      <div>
        <h1 className="font-chart text-title">{t('app.title')}</h1>
        <p className="text-ink-soft">
          {t('board.period', { from: formatMoment(harbour.period.from), to: formatMoment(harbour.period.to) })}
        </p>
      </div>
      <div className="flex flex-wrap gap-2">
        <Button tone="quiet" onClick={harbour.earlier}>
          {t('board.earlier')}
        </Button>
        <Button tone="quiet" onClick={harbour.later}>
          {t('board.later')}
        </Button>
        <Button onClick={dayPlan.plan} disabled={nothingToPlan || dayPlan.planning}>
          {t('dayPlan.open')}
        </Button>
      </div>
    </header>
  );
}

function StatusView({ harbour, dayPlan }: PartProps) {
  const { t } = useTranslation();
  return (
    <>
      {harbour.loading ? <Notice tone="progress">{t('board.loading')}</Notice> : null}
      {harbour.failed ? (
        <div className="grid justify-items-start gap-2">
          <Notice tone="problem">{t('board.failed')}</Notice>
          <Button onClick={harbour.retry}>{t('board.retry')}</Button>
        </div>
      ) : null}
      {dayPlan.planning ? <Notice tone="progress">{t('dayPlan.planning')}</Notice> : null}
      {dayPlan.problem ? <Notice tone="problem">{t(`dayPlan.${dayPlan.problem}`)}</Notice> : null}
    </>
  );
}

function SidebarView({ harbour, dayPlan }: PartProps) {
  const { t } = useTranslation();
  const { board, selected, choose } = harbour;
  return (
    <div className="grid min-w-0 grid-cols-1 content-start gap-5">
      {board && selected ? (
        <PlanPanel
          key={selected.id}
          call={selected}
          board={board}
          period={harbour.period}
          onSaved={harbour.remember}
          onClose={() => {
            choose(undefined);
          }}
        />
      ) : null}
      {dayPlan.proposal ? (
        <DayPlanView proposal={dayPlan.proposal} saving={dayPlan.saving} accept={dayPlan.accept} discard={dayPlan.discard} />
      ) : null}
      <CallListView title={t('calls.waiting')} calls={harbour.waiting} selectedId={selected?.id} onChoose={choose} />
      <CallListView title={t('calls.replan')} calls={harbour.replan} selectedId={selected?.id} onChoose={choose} />
    </div>
  );
}

export function BoardView({ harbour, dayPlan, bars }: BoardViewProps) {
  return (
    <main className="mx-auto grid max-w-[120rem] grid-cols-1 gap-4 p-3 sm:p-5">
      <ToolbarView harbour={harbour} dayPlan={dayPlan} />
      <StatusView harbour={harbour} dayPlan={dayPlan} />
      {harbour.board ? (
        <div className="grid grid-cols-1 items-start gap-5 xl:grid-cols-[minmax(0,1fr)_22rem]">
          <ChartView
            board={harbour.board}
            period={harbour.period}
            now={harbour.now}
            bars={bars}
            selected={harbour.selected}
            onChoose={harbour.choose}
          />
          <SidebarView harbour={harbour} dayPlan={dayPlan} />
        </div>
      ) : null}
    </main>
  );
}
