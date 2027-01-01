import type { Ref } from 'react';
import { useTranslation } from 'react-i18next';
import type { Board } from '../api/client';
import { CallListView } from '../calls/CallListView';
import { HarbourChart } from '../chart/HarbourChart';
import { DayPlanView } from '../dayPlan/DayPlanView';
import type { DayPlanModel } from '../dayPlan/useDayPlanBehavior';
import { PlanPanel } from '../plan/PlanPanel';
import { Button } from '../shared/Button';
import { Notice } from '../shared/Notice';
import { formatTime } from '../shared/time';
import type { BoardModel } from './useBoardBehavior';

interface BoardViewProps {
  board: BoardModel;
  dayPlan: DayPlanModel;
}

interface HeaderProps extends BoardViewProps {
  keepOpenButton: Ref<HTMLButtonElement>;
}

function Header({ board, dayPlan, keepOpenButton }: HeaderProps) {
  const { t } = useTranslation();
  const nothingToPlan = board.waiting.length + board.toReplan.length === 0;
  return (
    <header className="flex flex-wrap items-end justify-between gap-3 border-b-2 border-ink pb-3">
      <div>
        <h1 className="font-chart text-title font-semibold">{t('app.title')}</h1>
        <p className="text-note text-ink-soft">
          {t('board.period', { from: formatTime(board.period.from), to: formatTime(board.period.to) })}
        </p>
      </div>
      <div className="flex flex-wrap gap-2">
        <Button
          tone="quiet"
          onClick={() => {
            board.move(-1);
          }}
        >
          {t('board.earlier')}
        </Button>
        <Button
          tone="quiet"
          onClick={() => {
            board.move(1);
          }}
        >
          {t('board.later')}
        </Button>
        <Button ref={keepOpenButton} onClick={dayPlan.ask} disabled={nothingToPlan || dayPlan.isAsking || dayPlan.isSaving}>
          {t('dayPlan.open')}
        </Button>
      </div>
    </header>
  );
}

function Harbour({ board, dayPlan, data }: BoardViewProps & { data: Board }) {
  const { t } = useTranslation();
  const { chosen } = board;
  return (
    <div className="grid items-start gap-4 lg:grid-cols-[minmax(0,1fr)_22rem]">
      <HarbourChart
        board={data}
        period={board.period}
        previews={[...board.preview, ...(dayPlan.proposal?.visits ?? [])]}
        chosen={chosen}
        onChoose={board.choose}
      />
      <div className="grid min-w-0 gap-4">
        <DayPlanView dayPlan={dayPlan} />
        {chosen ? (
          <PlanPanel
            key={chosen.id}
            call={chosen}
            berths={data.berths}
            tides={data.tides}
            rules={data.rules}
            period={board.period}
            onClose={board.close}
          />
        ) : null}
        {board.isChosenGone ? <Notice tone="progress">{t('plan.gone')}</Notice> : null}
        <CallListView title={t('calls.waiting')} calls={board.waiting} chosenId={board.chosenId} onChoose={board.choose} />
        <CallListView title={t('calls.replan')} calls={board.toReplan} chosenId={board.chosenId} onChoose={board.choose} />
      </div>
    </div>
  );
}

export function BoardView({ board, dayPlan, keepOpenButton }: HeaderProps) {
  const { t } = useTranslation();
  return (
    <main className="grid grid-cols-[minmax(0,1fr)] gap-4 p-3 wrap-anywhere sm:p-5">
      <Header board={board} dayPlan={dayPlan} keepOpenButton={keepOpenButton} />
      {board.isFailed ? (
        <div className="grid justify-items-start gap-2">
          <Notice tone="problem">{t('board.failed')}</Notice>
          <Button onClick={board.retry}>{t('board.retry')}</Button>
        </div>
      ) : null}
      {board.data ? <Harbour board={board} dayPlan={dayPlan} data={board.data} /> : null}
      {!board.data && !board.isFailed ? <Notice tone="progress">{t('board.loading')}</Notice> : null}
    </main>
  );
}
