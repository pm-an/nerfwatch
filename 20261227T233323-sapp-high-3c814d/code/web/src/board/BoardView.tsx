import type { ReactNode } from 'react';
import { useTranslation } from 'react-i18next';
import type { Span } from '../harbour/tide';
import { formatStamp } from '../harbour/time';
import { Button } from '../shared/Button';
import { Notice } from '../shared/Notice';

interface BoardViewProps {
  period: Span | undefined;
  failed: boolean;
  retry: () => void;
  earlier: () => void;
  later: () => void;
  /** The loaded harbour, or undefined while there is none. */
  children: ReactNode;
}

function WaitingForHarbourView({ failed, retry }: Pick<BoardViewProps, 'failed' | 'retry'>) {
  const { t } = useTranslation();
  return (
    <div className="mx-auto mt-12 grid max-w-md gap-3 border-b-8 border-water pb-6">
      {failed ? (
        <>
          <Notice tone="problem">{t('board.failed')}</Notice>
          <Button onClick={retry}>{t('board.retry')}</Button>
        </>
      ) : (
        <Notice tone="progress">{t('board.loading')}</Notice>
      )}
    </div>
  );
}

export function BoardView({ period, failed, retry, earlier, later, children }: BoardViewProps) {
  const { t } = useTranslation();
  return (
    <>
      <header className="flex flex-wrap items-center justify-between gap-3 border-b-4 border-double border-ink bg-paper-raised px-3 py-2">
        <h1 className="font-chart text-title">{t('app.title')}</h1>
        {period ? (
          <div className="flex flex-wrap items-center gap-2">
            <p className="font-chart">{t('board.period', { from: formatStamp(t, period.from), to: formatStamp(t, period.to) })}</p>
            <div className="flex gap-2">
              <Button tone="quiet" onClick={earlier}>
                {t('board.earlier')}
              </Button>
              <Button tone="quiet" onClick={later}>
                {t('board.later')}
              </Button>
            </div>
          </div>
        ) : null}
      </header>
      <main className="p-3">{children ?? <WaitingForHarbourView failed={failed} retry={retry} />}</main>
    </>
  );
}
