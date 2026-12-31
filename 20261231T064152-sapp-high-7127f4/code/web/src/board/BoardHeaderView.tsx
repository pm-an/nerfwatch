import { useTranslation } from 'react-i18next';
import { Button } from '../shared/Button';
import { formatMoment, hoursAfter, VISIBLE_HOURS } from '../shared/time';
import type { useBoardBehavior } from './useBoardBehavior';

type BoardHeaderProps = Pick<ReturnType<typeof useBoardBehavior>, 'from' | 'showEarlier' | 'showLater' | 'canPlanDay' | 'dayPlan'>;

export function BoardHeaderView({ from, showEarlier, showLater, canPlanDay, dayPlan }: BoardHeaderProps) {
  const { t } = useTranslation();
  return (
    <header className="flex flex-wrap items-end justify-between gap-4 border-b-4 border-double border-ink pb-4">
      <div>
        <h1 className="font-chart text-title">{t('app.title')}</h1>
        <p className="text-note text-ink-soft">{t('app.subtitle')}</p>
      </div>
      <div className="flex flex-wrap items-center gap-3">
        {from ? (
          <p className="font-chart text-lead" aria-live="polite">
            {t('board.period', { from: formatMoment(from), to: formatMoment(hoursAfter(from, VISIBLE_HOURS)) })}
          </p>
        ) : null}
        <div className="flex gap-3">
          <Button tone="quiet" onClick={showEarlier} disabled={!from}>
            {t('board.earlier')}
          </Button>
          <Button tone="quiet" onClick={showLater} disabled={!from}>
            {t('board.later')}
          </Button>
        </div>
        <Button onClick={dayPlan.open} disabled={!canPlanDay || dayPlan.isPlanning}>
          {t('dayPlan.open')}
        </Button>
      </div>
    </header>
  );
}
