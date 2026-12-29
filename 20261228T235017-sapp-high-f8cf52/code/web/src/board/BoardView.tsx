import type { Ref } from 'react';
import { useTranslation } from 'react-i18next';
import { CallListView } from '../calls/CallListView';
import { HarbourChartView } from '../chart/HarbourChartView';
import { LegendView } from '../chart/LegendView';
import type { ChartModel } from '../chart/model';
import { DayPlanView } from '../dayPlan/DayPlanView';
import type { DayPlanBehavior } from '../dayPlan/useDayPlanBehavior';
import { PlanPanel } from '../plan/PlanPanel';
import { Button } from '../shared/Button';
import { Notice } from '../shared/Notice';
import { formatMoment, PERIOD } from '../time';
import type { BoardBehavior } from './useBoardBehavior';

interface BoardViewProps {
  harbour: BoardBehavior;
  dayPlan: DayPlanBehavior;
  chart: ChartModel | undefined;
  openRef: Ref<HTMLButtonElement>;
  headingRef: Ref<HTMLHeadingElement>;
}

function HeaderView({ harbour, dayPlan, openRef }: Pick<BoardViewProps, 'harbour' | 'dayPlan' | 'openRef'>) {
  const { t } = useTranslation();
  const nothingToPlan = harbour.waiting.length + harbour.replan.length === 0;
  return (
    <header className="flex flex-wrap items-center justify-between gap-3 border-b-4 border-double border-ink pb-3">
      <h1 tabIndex={-1} className="font-chart text-title">{t('app.title')}</h1>
      <div className="flex flex-wrap items-center gap-2">
        <Button tone="quiet" onClick={() => {
          harbour.move(-24);
        }}>
          {t('board.earlier')}
        </Button>
        {harbour.from === undefined ? null : (
          <p className="text-note">
            {t('board.period', { from: formatMoment(harbour.from), to: formatMoment(harbour.from + PERIOD) })}
          </p>
        )}
        <Button tone="quiet" onClick={() => {
          harbour.move(24);
        }}>
          {t('board.later')}
        </Button>
      </div>
      <Button ref={openRef} onClick={dayPlan.plan} disabled={nothingToPlan || dayPlan.planning}>
        {t('dayPlan.open')}
      </Button>
    </header>
  );
}

function StatusView({ harbour, dayPlan }: Pick<BoardViewProps, 'harbour' | 'dayPlan'>) {
  const { t } = useTranslation();
  return (
    <>
      {harbour.failed ? (
        <Notice tone="problem">
          <p className="mb-2">{t('board.failed')}</p>
          <Button tone="quiet" onClick={harbour.retry}>
            {t('board.retry')}
          </Button>
        </Notice>
      ) : null}
      {!harbour.failed && !harbour.board ? <Notice tone="progress">{t('board.loading')}</Notice> : null}
      {dayPlan.planning ? <Notice tone="progress">{t('dayPlan.planning')}</Notice> : null}
      {dayPlan.changed ? <Notice tone="problem">{t('dayPlan.changed')}</Notice> : null}
      {dayPlan.failed ? <Notice tone="problem">{t('dayPlan.failed')}</Notice> : null}
    </>
  );
}

export function BoardView({ harbour, dayPlan, chart, openRef, headingRef }: BoardViewProps) {
  const { board, selected, waiting, replan } = harbour;
  return (
    <div className="mx-auto grid max-w-[125rem] grid-cols-[minmax(0,1fr)] gap-4 p-3 sm:p-5">
      <HeaderView harbour={harbour} dayPlan={dayPlan} openRef={openRef} />
      <main className="grid grid-cols-[minmax(0,1fr)] gap-4">
        <StatusView harbour={harbour} dayPlan={dayPlan} />
        {board && chart ? (
          <div className="grid grid-cols-[minmax(0,1fr)] items-start gap-4 xl:grid-cols-[minmax(0,1fr)_22rem]">
            <div className="grid min-w-0 grid-cols-[minmax(0,1fr)] gap-2">
              <HarbourChartView chart={chart} selectedId={selected?.id} onSelect={harbour.select} />
              <LegendView />
            </div>
            <div className="grid min-w-0 grid-cols-[minmax(0,1fr)] gap-4">
              {selected ? (
                <PlanPanel key={selected.id} call={selected} board={board} from={chart.from} onClose={harbour.close} />
              ) : null}
              {dayPlan.proposal ? (
                <DayPlanView dayPlan={dayPlan} headingRef={headingRef} proposal={dayPlan.proposal} calls={board.calls} />
              ) : null}
              <CallListView title="calls.waiting" calls={waiting} selectedId={selected?.id} onSelect={harbour.select} />
              <CallListView title="calls.replan" calls={replan} selectedId={selected?.id} onSelect={harbour.select} />
            </div>
          </div>
        ) : null}
      </main>
    </div>
  );
}
