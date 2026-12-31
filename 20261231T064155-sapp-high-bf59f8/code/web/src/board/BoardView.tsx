import type { ReactNode } from 'react';
import { useTranslation } from 'react-i18next';
import { Button } from '../shared/Button';
import { Notice } from '../shared/Notice';
import { formatMoment, PERIOD } from '../shared/time';

interface BoardViewProps {
  from: number | null;
  loading: boolean;
  failed: boolean;
  onRetry: () => void;
  onMove: (days: number) => void;
  dayPlanButton: ReactNode;
  chart: ReactNode;
  sidebar: ReactNode;
}

export function BoardView(props: BoardViewProps) {
  const { t } = useTranslation();
  return (
    <div className="mx-auto grid max-w-[120rem] gap-4 p-3 sm:p-5">
      <header className="flex flex-wrap items-center gap-x-6 gap-y-3 border-b-4 border-double border-ink pb-3">
        <h1 className="font-chart text-title">{t('app.title')}</h1>
        {props.from === null ? null : (
          <div className="flex flex-wrap items-center gap-2">
            <Button tone="quiet" onClick={() => { props.onMove(-1); }}>
              {t('board.earlier')}
            </Button>
            <Button tone="quiet" onClick={() => { props.onMove(1); }}>
              {t('board.later')}
            </Button>
            <p className="font-chart text-lead">
              {t('board.range', { from: formatMoment(props.from), to: formatMoment(props.from + PERIOD) })}
            </p>
          </div>
        )}
        <div className="sm:ml-auto">{props.dayPlanButton}</div>
      </header>
      <main className="grid gap-4">
        {props.loading ? <Notice tone="progress">{t('board.loading')}</Notice> : null}
        {props.failed ? (
          <Notice tone="problem">
            <div className="flex flex-wrap items-center justify-between gap-3">
              <span>{t('board.failed')}</span>
              <Button onClick={props.onRetry}>{t('board.retry')}</Button>
            </div>
          </Notice>
        ) : null}
        {props.chart ? (
          <div className="grid items-start gap-4 lg:grid-cols-[minmax(0,1fr)_19rem]">
            <div className="min-w-0">{props.chart}</div>
            <div className="grid min-w-0 gap-4 [overflow-wrap:anywhere]">{props.sidebar}</div>
          </div>
        ) : null}
      </main>
    </div>
  );
}
