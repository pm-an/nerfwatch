import type { ReactNode } from 'react';
import { useTranslation } from 'react-i18next';
import { Button } from '../shared/Button';
import { Notice } from '../shared/Notice';
import { formatShort } from '../shared/time';
import { PERIOD } from './period';

interface BoardViewProps {
  from: number | undefined;
  /** The harbour could not be read, or not read again. */
  failed: boolean;
  onRetry: () => void;
  onMove: (hours: number) => void;
  /** The harbour, once it has been read. */
  children: ReactNode;
}

export function BoardView({ from, failed, onRetry, onMove, children }: BoardViewProps) {
  const { t } = useTranslation();
  const loading = !failed && !children;
  return (
    <div className="mx-auto grid max-w-[120rem] grid-cols-[minmax(0,1fr)] gap-4 p-3 sm:p-4">
      <header className="flex flex-wrap items-center justify-between gap-3 border-b-2 border-ink pb-3">
        <h1 className="font-chart text-title font-bold">{t('app.title')}</h1>
        <div className="flex flex-wrap items-center gap-2">
          {from === undefined ? null : (
            <p className="font-chart">{t('board.period', { from: formatShort(from), to: formatShort(from + PERIOD) })}</p>
          )}
          <div className="flex gap-2">
            <Button
              tone="quiet"
              disabled={from === undefined}
              onClick={() => {
                onMove(-24);
              }}
            >
              {t('board.earlier')}
            </Button>
            <Button
              tone="quiet"
              disabled={from === undefined}
              onClick={() => {
                onMove(24);
              }}
            >
              {t('board.later')}
            </Button>
          </div>
        </div>
      </header>
      <main className="grid grid-cols-[minmax(0,1fr)] gap-4">
        {failed ? (
          <Notice tone="problem">
            <p className="mb-2">{t('board.failed')}</p>
            <Button tone="quiet" onClick={onRetry}>
              {t('board.retry')}
            </Button>
          </Notice>
        ) : null}
        {loading ? <Notice tone="progress">{t('board.loading')}</Notice> : null}
        {children}
      </main>
    </div>
  );
}
