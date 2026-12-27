import { useId } from 'react';
import { useTranslation } from 'react-i18next';
import { Button } from '../shared/Button';
import { formatTime } from '../shared/time';
import type { DayPlan } from './useDayPlanBehavior';

export function DayPlanView({ proposal, heading, isSaving, accept, discard }: DayPlan) {
  const { t } = useTranslation();
  const id = useId();
  if (!proposal) {
    return null;
  }
  const { stays, leftOut } = proposal;
  return (
    <section aria-labelledby={id} className="surfacing grid gap-4 rounded-chart border border-ship-preview bg-paper-raised p-4">
      <h2 id={id} ref={heading} tabIndex={-1} className="font-chart text-title">
        {t('dayPlan.title')}
      </h2>
      <div className="grid gap-6 md:grid-cols-2">
        <div className="grid content-start gap-2">
          <h3 id={`${id}-stays`} className="font-medium">
            {t('dayPlan.proposed')}
          </h3>
          <ol aria-labelledby={`${id}-stays`} className="grid gap-1 border-l-4 border-ship-preview pl-3">
            {stays.map(({ key, vessel, berth, arrival }) => (
              <li key={key} className="wrap-anywhere">
                {t('board.stay', { vessel, berth, arrival: formatTime(arrival) })}
              </li>
            ))}
          </ol>
        </div>
        {leftOut.length > 0 ? (
          <div className="grid content-start gap-2">
            <h3 id={`${id}-left-out`} className="font-medium">
              {t('dayPlan.leftOut')}
            </h3>
            <ul aria-labelledby={`${id}-left-out`} className="grid gap-1 border-l-4 border-problem pl-3">
              {proposal.plan.leftOut.map((callId, index) => (
                <li key={callId} className="wrap-anywhere">
                  {leftOut[index]}
                </li>
              ))}
            </ul>
          </div>
        ) : null}
      </div>
      <div className="flex flex-wrap gap-3">
        <Button disabled={isSaving || stays.length === 0} onClick={accept}>
          {t('dayPlan.accept')}
        </Button>
        <Button tone="quiet" disabled={isSaving} onClick={discard}>
          {t('dayPlan.discard')}
        </Button>
      </div>
    </section>
  );
}
