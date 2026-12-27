import type { ReactNode } from 'react';
import { useTranslation } from 'react-i18next';
import { Button } from '../shared/Button';
import { Notice } from '../shared/Notice';
import { formatMoment } from '../shared/time';
import type { Period } from './period';

interface BoardViewProps {
  period: Period | undefined;
  isLoading: boolean;
  failed: boolean;
  dayPlan: { problem: 'changed' | 'failed' | null; isPlanning: boolean; canPropose: boolean; propose: () => void };
  children: ReactNode;
  onEarlier: () => void;
  onLater: () => void;
  onRetry: () => void;
}

/** The frame of the page: title, period, and what is loading or went wrong. The harbour itself comes as children. */
export function BoardView({ period, isLoading, failed, dayPlan, children, onEarlier, onLater, onRetry }: BoardViewProps) {
  const { t } = useTranslation();
  return (
    <main className="grid gap-4 p-4 lg:px-8 lg:py-6">
      <header className="flex flex-wrap items-end justify-between gap-x-8 gap-y-3 border-b-2 border-ink pb-3">
        <div>
          <h1 className="font-chart text-title leading-tight">{t('app.title')}</h1>
          <p className="min-h-6 text-ink-soft">
            {period ? t('board.period', { from: formatMoment(period.from), to: formatMoment(period.to) }) : null}
          </p>
        </div>
        <div className="flex flex-wrap gap-2">
          <Button tone="quiet" disabled={!period} onClick={onEarlier}>
            {t('board.earlier')}
          </Button>
          <Button tone="quiet" disabled={!period} onClick={onLater}>
            {t('board.later')}
          </Button>
          <Button disabled={!dayPlan.canPropose} onClick={dayPlan.propose}>
            {t('dayPlan.open')}
          </Button>
        </div>
      </header>
      {isLoading ? <Notice tone="progress">{t('board.loading')}</Notice> : null}
      {dayPlan.isPlanning ? <Notice tone="progress">{t('dayPlan.planning')}</Notice> : null}
      {dayPlan.problem ? <Notice tone="problem">{t(`dayPlan.${dayPlan.problem}`)}</Notice> : null}
      {failed ? (
        <div className="grid justify-items-start gap-3">
          <Notice tone="problem">{t('board.failed')}</Notice>
          <Button onClick={onRetry}>{t('board.retry')}</Button>
        </div>
      ) : null}
      {children}
    </main>
  );
}
