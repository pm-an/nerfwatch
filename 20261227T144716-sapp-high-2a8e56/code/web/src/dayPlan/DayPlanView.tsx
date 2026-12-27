import { useId } from 'react';
import { useTranslation } from 'react-i18next';
import { Button } from '../shared/Button';
import type { useDayPlanRegionBehavior } from './useDayPlanRegionBehavior';

type DayPlanViewProps = ReturnType<typeof useDayPlanRegionBehavior>;

export function DayPlanView({ heading, stays, leftOut, isSaving, onAccept, onDiscard }: DayPlanViewProps) {
  const { t } = useTranslation();
  const id = useId();
  return (
    <section aria-labelledby={`${id}-title`} className="grid gap-4 border-t-4 border-double border-ship-preview bg-paper-raised p-4">
      <h2 id={`${id}-title`} ref={heading} tabIndex={-1} className="font-chart text-lead">
        {t('dayPlan.title')}
      </h2>
      <div className="grid gap-6 md:grid-cols-[2fr_1fr]">
        <div className="grid content-start gap-2">
          <h3 id={`${id}-stays`} className="font-medium">
            {t('dayPlan.proposed')}
          </h3>
          <ul aria-labelledby={`${id}-stays`} className="grid gap-1">
            {stays.length === 0 ? <li>{t('calls.empty')}</li> : null}
            {stays.map((stay) => (
              <li key={stay.id} className="wrap-anywhere">
                {t('board.stay', stay)}
              </li>
            ))}
          </ul>
        </div>
        {leftOut.length > 0 ? (
          <div className="grid content-start gap-2">
            <h3 id={`${id}-left`} className="font-medium">
              {t('dayPlan.leftOut')}
            </h3>
            <ul aria-labelledby={`${id}-left`} className="grid gap-1">
              {leftOut.map((call) => (
                <li key={call.id} className="wrap-anywhere">
                  {call.vessel}
                </li>
              ))}
            </ul>
          </div>
        ) : null}
      </div>
      <div className="flex flex-wrap gap-3">
        <Button onClick={onAccept} disabled={isSaving || stays.length === 0}>
          {t('dayPlan.accept')}
        </Button>
        <Button tone="quiet" onClick={onDiscard} disabled={isSaving}>
          {t('dayPlan.discard')}
        </Button>
      </div>
    </section>
  );
}
