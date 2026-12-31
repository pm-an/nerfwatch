import { useId } from 'react';
import { useTranslation } from 'react-i18next';
import { Button } from '../shared/Button';
import { focusOnMount } from '../shared/focusOnMount';
import { Notice } from '../shared/Notice';
import { formatMoment } from '../shared/time';
import type { DayPlanModel } from './useDayPlanBehavior';

export function DayPlanButtonView({ disabled, onPlan }: { disabled: boolean; onPlan: () => void }) {
  const { t } = useTranslation();
  return (
    <Button disabled={disabled} onClick={onPlan}>
      {t('dayPlan.open')}
    </Button>
  );
}

function Proposal({ model }: { model: DayPlanModel }) {
  const { t } = useTranslation();
  const titleId = useId();
  const staysId = useId();
  const leftOutId = useId();
  const { proposal } = model;
  if (!proposal) {
    return null;
  }

  return (
    <section aria-labelledby={titleId} className="grid gap-3 border border-ship-preview bg-paper-raised p-4">
      <h2 id={titleId} ref={focusOnMount} tabIndex={-1} className="font-chart text-lead font-semibold">
        {t('dayPlan.title')}
      </h2>
      <h3 id={staysId} className="font-chart font-semibold">
        {t('dayPlan.proposed')}
      </h3>
      {proposal.stays.length === 0 ? <p>{t('dayPlan.none')}</p> : null}
      <ul aria-labelledby={staysId} className="grid gap-1">
        {proposal.stays.map((stay) => (
          <li key={stay.callId} className="border-l-4 border-ship-preview pl-2">
            {t('board.stay', { vessel: stay.vessel, berth: stay.berth, arrival: formatMoment(Date.parse(stay.arrival)) })}
          </li>
        ))}
      </ul>
      {proposal.leftOut.length > 0 ? (
        <>
          <h3 id={leftOutId} className="font-chart font-semibold">
            {t('dayPlan.leftOut')}
          </h3>
          <ul aria-labelledby={leftOutId}>
            {proposal.leftOut.map((call) => (
              <li key={call.id}>{call.vessel}</li>
            ))}
          </ul>
        </>
      ) : null}
      <div className="flex flex-wrap gap-2">
        <Button disabled={model.saving || proposal.stays.length === 0} onClick={model.accept}>
          {t('dayPlan.accept')}
        </Button>
        <Button tone="quiet" onClick={model.discard}>
          {t('dayPlan.discard')}
        </Button>
      </div>
    </section>
  );
}

export function DayPlanView({ model }: { model: DayPlanModel }) {
  const { t } = useTranslation();
  return (
    <>
      {model.planning ? <Notice tone="progress">{t('dayPlan.planning')}</Notice> : null}
      {model.problem ? <Notice tone="problem">{t(`dayPlan.${model.problem}`)}</Notice> : null}
      <Proposal model={model} />
    </>
  );
}
