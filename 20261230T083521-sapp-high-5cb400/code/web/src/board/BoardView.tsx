import type { ReactNode } from 'react';
import { useTranslation } from 'react-i18next';
import { PERIOD_HOURS, type LoadedBoard } from '../api/queries';
import { CallListView } from '../calls/CallListView';
import { ChartView } from '../chart/ChartView';
import type { Ship } from '../chart/layout';
import { DayPlanView } from '../dayplan/DayPlanView';
import type { DayPlanBehavior } from '../dayplan/useDayPlanBehavior';
import { Button } from '../shared/Button';
import { Notice } from '../shared/Notice';
import { formatTime, HOUR } from '../shared/time';
import type { BoardBehavior } from './useBoardBehavior';

interface BoardViewProps {
  view: BoardBehavior;
  day: DayPlanBehavior;
  ships: Ship[];
  panel: ReactNode;
}

export function BoardView({ view, day, ships, panel }: BoardViewProps) {
  const { t } = useTranslation();
  return (
    <main className="mx-auto grid max-w-[120rem] grid-cols-[minmax(0,1fr)] gap-4 p-3 sm:p-5">
      <HeaderView view={view} day={day} />
      {view.loading ? <Notice tone="progress">{t('board.loading')}</Notice> : null}
      {view.failed ? (
        <Notice tone="problem">
          <div className="flex flex-wrap items-center gap-3">
            {t('board.failed')}
            <Button onClick={view.retry}>{t('board.retry')}</Button>
          </div>
        </Notice>
      ) : null}
      {day.planning ? <Notice tone="progress">{t('dayPlan.planning')}</Notice> : null}
      {day.problem ? <Notice tone="problem">{t(day.problem === 'changed' ? 'dayPlan.changed' : 'dayPlan.failed')}</Notice> : null}
      {view.board ? <HarbourView view={view} board={view.board} day={day} ships={ships} panel={panel} /> : null}
    </main>
  );
}

function HeaderView({ view, day }: { view: BoardBehavior; day: DayPlanBehavior }) {
  const { t } = useTranslation();
  const open = view.board?.calls.some((call) => call.status === 'Waiting' || call.status === 'NeedsReplan') ?? false;
  const still = view.from === null;
  return (
    <header className="flex flex-wrap items-center justify-between gap-3 border-b-4 border-double border-ink pb-3">
      <h1 className="font-chart text-title tracking-wide">{t('app.title')}</h1>
      <div className="flex flex-wrap items-center gap-2">
        <Button
          tone="quiet"
          disabled={still}
          onClick={() => {
            view.move(-1);
          }}
        >
          {t('board.earlier')}
        </Button>
        {view.from === null ? null : (
          <p className="font-chart">{t('app.period', { from: formatTime(view.from), to: formatTime(view.from + PERIOD_HOURS * HOUR) })}</p>
        )}
        <Button
          tone="quiet"
          disabled={still}
          onClick={() => {
            view.move(1);
          }}
        >
          {t('board.later')}
        </Button>
        <Button disabled={!open || day.planning} onClick={day.open}>
          {t('dayPlan.open')}
        </Button>
      </div>
    </header>
  );
}

function HarbourView({ view, board, day, ships, panel }: BoardViewProps & { board: LoadedBoard }) {
  const { t } = useTranslation();
  const lists = [
    { title: t('calls.waiting'), calls: board.calls.filter((call) => call.status === 'Waiting') },
    { title: t('calls.replan'), calls: board.calls.filter((call) => call.status === 'NeedsReplan') },
  ];
  return (
    <div className="grid grid-cols-[minmax(0,1fr)] items-start gap-4 lg:grid-cols-[minmax(0,1fr)_22rem]">
      <ChartView
        board={board}
        ships={ships}
        now={view.loadedAt}
        water={view.selected ? { vessel: view.selected.vesselName, windows: view.windows } : null}
        selectedId={view.selected?.id}
        onChoose={view.choose}
      />
      <div className="grid grid-cols-[minmax(0,1fr)] gap-4">
        {panel}
        {day.proposal ? <DayPlanView proposal={day.proposal} day={day} /> : null}
        {lists.map((list) => (
          <CallListView key={list.title} {...list} selectedId={view.selected?.id} onChoose={view.choose} />
        ))}
      </div>
    </div>
  );
}
