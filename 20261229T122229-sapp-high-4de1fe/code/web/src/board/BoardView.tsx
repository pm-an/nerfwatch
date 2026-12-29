import { useTranslation } from 'react-i18next';
import { CallListView } from '../calls/CallListView';
import { Chart } from '../chart/Chart';
import type { Stay } from '../chart/layout';
import { DayPlanView } from '../dayplan/DayPlanView';
import type { DayPlanModel } from '../dayplan/useDayPlanBehavior';
import { PlanPanel } from '../plan/PlanPanel';
import { Button } from '../shared/Button';
import { Notice } from '../shared/Notice';
import { formatTime, PERIOD } from '../shared/time';
import type { BoardModel } from './useBoardBehavior';

interface BoardViewProps {
  model: BoardModel;
  dayPlan: DayPlanModel;
  offered: readonly Stay[];
}

function HeaderView({ from, earlier, later }: Pick<BoardModel, 'from' | 'earlier' | 'later'>) {
  const { t } = useTranslation();
  return (
    <header className="flex flex-wrap items-center justify-between gap-3 border-b-4 border-double border-ink pb-3">
      <h1 className="font-chart text-title font-bold tracking-wide">{t('app.title')}</h1>
      <div className="flex flex-wrap items-center gap-2">
        <Button tone="quiet" onClick={earlier}>
          {t('board.earlier')}
        </Button>
        <p className="font-chart text-lead" aria-live="polite">
          {t('board.period', { from: formatTime(from), to: formatTime(from + PERIOD) })}
        </p>
        <Button tone="quiet" onClick={later}>
          {t('board.later')}
        </Button>
      </div>
    </header>
  );
}

function ChosenView({ model }: { model: BoardModel }) {
  const { t } = useTranslation();
  const { board, call, callId } = model;
  if (!board || callId === undefined) {
    return null;
  }
  if (!call) {
    return (
      <Notice tone="problem">
        <p>{t('plan.gone')}</p>
        <Button tone="quiet" onClick={model.close}>
          {t('plan.close')}
        </Button>
      </Notice>
    );
  }
  return (
    <PlanPanel key={call.id} call={call} gone={model.gone} board={board} from={model.from} suggestion={model.suggestion} onSaved={model.remember} onClose={model.close} />
  );
}

export function BoardView({ model, dayPlan, offered }: BoardViewProps) {
  const { t } = useTranslation();
  const { board, waiting, replan, callId, choose } = model;
  return (
    <main className="mx-auto grid max-w-[120rem] grid-cols-[minmax(0,1fr)] gap-4 p-3 sm:p-5">
      <HeaderView {...model} />
      {model.failed ? (
        <Notice tone="problem">
          <p>{t('board.failed')}</p>
          <Button tone="quiet" onClick={model.retry}>
            {t('board.retry')}
          </Button>
        </Notice>
      ) : null}
      {!board && !model.failed ? <Notice tone="progress">{t('board.loading')}</Notice> : null}
      {board ? (
        <div className="grid grid-cols-[minmax(0,1fr)] items-start gap-4 lg:grid-cols-[minmax(0,1fr)_22rem]">
          <Chart board={board} from={model.from} chosen={model.gone ? undefined : model.call} offered={offered} onChoose={choose} />
          <div className="grid min-w-0 gap-4">
            <ChosenView model={model} />
            <DayPlanView {...dayPlan} empty={waiting.length + replan.length === 0} />
            <CallListView title={t('calls.waiting')} calls={waiting} chosenId={callId} onChoose={choose} />
            <CallListView title={t('calls.replan')} calls={replan} chosenId={callId} onChoose={choose} />
          </div>
        </div>
      ) : null}
    </main>
  );
}
