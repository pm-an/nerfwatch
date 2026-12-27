import type { ReactNode } from 'react';
import { useTranslation } from 'react-i18next';
import { CallListView } from '../calls/CallListView';
import { Button } from '../shared/Button';
import { Notice } from '../shared/Notice';
import { formatTime, PERIOD } from '../time';
import type { BoardModel } from './useBoardBehavior';

interface BoardViewProps {
  model: BoardModel;
  planDay: { disabled: boolean; onPlan: () => void };
  chart: ReactNode;
  panels: ReactNode;
}

function HeaderView({ model, planDay }: Pick<BoardViewProps, 'model' | 'planDay'>) {
  const { t } = useTranslation();
  return (
    <header className="flex flex-wrap items-center gap-3 border-b-4 border-double border-ink pb-3">
      <h1 className="mr-auto font-chart text-title">{t('app.title')}</h1>
      {model.from === undefined ? null : (
        <p className="text-note text-ink-soft">
          {t('board.period', { from: formatTime(model.from), to: formatTime(model.from + PERIOD) })}
        </p>
      )}
      <div className="flex flex-wrap gap-2">
        <Button tone="quiet" onClick={model.earlier}>
          {t('board.earlier')}
        </Button>
        <Button tone="quiet" onClick={model.later}>
          {t('board.later')}
        </Button>
        <Button disabled={planDay.disabled} onClick={planDay.onPlan}>
          {t('dayPlan.open')}
        </Button>
      </div>
    </header>
  );
}

function StateView({ model }: { model: BoardModel }) {
  const { t } = useTranslation();
  if (model.failed) {
    return (
      <Notice tone="problem">
        <p className="mb-2">{t('board.failed')}</p>
        <Button tone="quiet" disabled={model.loading} onClick={model.retry}>
          {t('board.retry')}
        </Button>
      </Notice>
    );
  }
  return model.board ? null : <Notice tone="progress">{t('board.loading')}</Notice>;
}

export function BoardView({ model, planDay, chart, panels }: BoardViewProps) {
  const { t } = useTranslation();
  return (
    <main className="mx-auto grid max-w-[120rem] grid-cols-[minmax(0,1fr)] gap-3 p-3">
      <HeaderView model={model} planDay={planDay} />
      <StateView model={model} />
      {model.board ? (
        <div className="grid grid-cols-[minmax(0,1fr)] items-start gap-3 lg:grid-cols-[minmax(0,1fr)_20rem]">
          {chart}
          <div className="grid min-w-0 grid-cols-[minmax(0,1fr)] gap-4">
            {panels}
            {model.selectedId !== undefined && !model.selected ? <Notice tone="progress">{t('plan.missing')}</Notice> : null}
            <CallListView title={t('calls.waiting')} calls={model.waiting} selectedId={model.selectedId} onChoose={model.choose} />
            <CallListView title={t('calls.replan')} calls={model.replan} selectedId={model.selectedId} onChoose={model.choose} />
          </div>
        </div>
      ) : null}
    </main>
  );
}
