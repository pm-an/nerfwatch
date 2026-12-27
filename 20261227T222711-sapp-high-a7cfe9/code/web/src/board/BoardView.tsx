import type { ReactNode } from 'react';
import { useTranslation } from 'react-i18next';
import { Button } from '../shared/Button';
import { Notice } from '../shared/Notice';

interface HeaderProps {
  period: string | undefined;
  planning: boolean;
  canPlan: boolean;
  onMove: (hours: number) => void;
  onPlanDay: () => void;
}

interface BoardViewProps extends HeaderProps {
  loading: boolean;
  failed: boolean;
  dayPlanProblem: 'changed' | 'failed' | undefined;
  chart: ReactNode;
  side: ReactNode;
  onRetry: () => void;
}

function HeaderView({ period, planning, canPlan, onMove, onPlanDay }: HeaderProps) {
  const { t } = useTranslation();
  const moves = [
    { label: t('board.earlier'), hours: -24 },
    { label: t('board.later'), hours: 24 },
  ];
  return (
    <header className="flex flex-wrap items-center justify-between gap-3 border-b-4 border-double border-ink pb-3">
      <h1 tabIndex={-1} className="font-chart text-title font-semibold tracking-wide">
        {t('app.title')}
      </h1>
      <p className="font-chart text-lead text-ink-soft">{period}</p>
      <div className="flex flex-wrap gap-2">
        <div role="group" aria-label={t('board.move')} className="flex gap-2">
          {moves.map((move) => (
            <Button
              key={move.hours}
              tone="quiet"
              disabled={period === undefined}
              onClick={() => {
                onMove(move.hours);
              }}
            >
              {move.label}
            </Button>
          ))}
        </div>
        <Button onClick={onPlanDay} disabled={!canPlan || planning}>
          {t('dayPlan.open')}
        </Button>
      </div>
    </header>
  );
}

export function BoardView({ loading, failed, dayPlanProblem, chart, side, onRetry, ...header }: BoardViewProps) {
  const { t } = useTranslation();
  return (
    <div className="mx-auto grid max-w-480 grid-cols-[minmax(0,1fr)] gap-4 p-3 sm:p-6">
      <HeaderView {...header} />
      <main className="grid grid-cols-[minmax(0,1fr)] gap-4">
        {header.planning ? <Notice tone="progress">{t('dayPlan.planning')}</Notice> : null}
        {dayPlanProblem ? <Notice tone="problem">{t(`dayPlan.${dayPlanProblem}`)}</Notice> : null}
        {failed ? (
          <Notice tone="problem">
            <div className="flex flex-wrap items-center justify-between gap-3">
              <p>{t('board.failed')}</p>
              <Button tone="quiet" onClick={onRetry}>
                {t('board.retry')}
              </Button>
            </div>
          </Notice>
        ) : null}
        {loading ? <Notice tone="progress">{t('board.loading')}</Notice> : null}
        {chart ? (
          <div className="grid grid-cols-[minmax(0,1fr)] items-start gap-4 xl:grid-cols-[minmax(0,1fr)_21rem]">
            {chart}
            <div className="grid grid-cols-[minmax(0,1fr)] items-start gap-4 md:grid-cols-[repeat(2,minmax(0,1fr))] xl:grid-cols-[minmax(0,1fr)]">{side}</div>
          </div>
        ) : null}
      </main>
    </div>
  );
}
