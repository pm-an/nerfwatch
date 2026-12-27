import { useId } from 'react';
import { useTranslation } from 'react-i18next';
import { Button } from '../shared/Button';
import { focusOnMount } from '../shared/focus';
import { Notice } from '../shared/Notice';
import { formatMoment } from '../time';
import type { DayPlanModel } from './useDayPlanBehavior';

const alerts = { changed: 'dayPlan.changed', failed: 'dayPlan.failed' } as const;

export function DayPlanView({ dayPlan }: { dayPlan: DayPlanModel }) {
  const { t } = useTranslation();
  const titleId = useId();
  const { proposal, alert, planning, saving } = dayPlan;
  return (
    <>
      {alert ? <Notice tone="problem">{t(alerts[alert])}</Notice> : null}
      {planning ? <Notice tone="progress">{t('dayPlan.planning')}</Notice> : null}
      {proposal ? (
        <section aria-labelledby={titleId} className="grid grid-cols-[minmax(0,1fr)] gap-3 rounded-chart border-2 border-dashed border-ship-preview bg-paper-raised p-4">
          <h2 id={titleId} ref={focusOnMount} tabIndex={-1} className="font-chart text-title leading-tight">
            {t('dayPlan.title')}
          </h2>
          <h3 className="font-semibold">{t('dayPlan.proposed')}</h3>
          <ul aria-label={t('dayPlan.proposed')} className="grid grid-cols-[minmax(0,1fr)] gap-1">
            {proposal.stays.map((stay) => (
              <li key={stay.callId} className="wrap-anywhere">
                {t('board.stay', { vessel: stay.vessel, berth: stay.berth, arrival: formatMoment(Date.parse(stay.arrival)) })}
              </li>
            ))}
          </ul>
          {proposal.stays.length === 0 ? <p>{t('dayPlan.none')}</p> : null}
          {proposal.leftOut.length > 0 ? (
            <>
              <h3 className="font-semibold text-problem">{t('dayPlan.leftOut')}</h3>
              <ul aria-label={t('dayPlan.leftOut')} className="grid grid-cols-[minmax(0,1fr)] gap-1">
                {proposal.leftOut.map((call) => (
                  <li key={call.id} className="wrap-anywhere">{call.vessel}</li>
                ))}
              </ul>
            </>
          ) : null}
          <div className="flex flex-wrap gap-2">
            <Button onClick={dayPlan.accept} disabled={saving || proposal.stays.length === 0}>{t('dayPlan.accept')}</Button>
            <Button tone="quiet" onClick={dayPlan.discard} disabled={saving}>{t('dayPlan.discard')}</Button>
          </div>
        </section>
      ) : null}
    </>
  );
}
