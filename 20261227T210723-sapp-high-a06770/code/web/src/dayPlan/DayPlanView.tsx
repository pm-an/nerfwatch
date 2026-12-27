import { useId } from 'react';
import { useTranslation } from 'react-i18next';
import { Button } from '../shared/Button';
import { Notice } from '../shared/Notice';
import type { DayPlanModel } from './useDayPlanBehavior';

function ProposalView({ model, proposal }: { model: DayPlanModel; proposal: NonNullable<DayPlanModel['proposal']> }) {
  const { t } = useTranslation();
  const staysId = useId();
  const leftOutId = useId();
  return (
    <section
      aria-label={t('dayPlan.title')}
      className="grid gap-2 rounded-chart border-2 border-dashed border-ship-preview bg-paper-raised p-3"
    >
      <h2 className="font-chart text-title leading-tight">{t('dayPlan.title')}</h2>
      <h3 id={staysId} className="font-medium">
        {t('dayPlan.proposed')}
      </h3>
      <ul aria-labelledby={staysId} className="grid gap-1 wrap-anywhere">
        {proposal.stays.map((stay) => (
          <li key={stay.callId}>{t('board.stay', stay)}</li>
        ))}
      </ul>
      {proposal.leftOut.length > 0 ? (
        <>
          <h3 id={leftOutId} className="font-medium">
            {t('dayPlan.leftOut')}
          </h3>
          <ul aria-labelledby={leftOutId} className="grid gap-1 wrap-anywhere">
            {proposal.leftOut.map((call) => (
              <li key={call.callId}>{call.vessel}</li>
            ))}
          </ul>
        </>
      ) : null}
      <Button disabled={proposal.stays.length === 0 || model.saving} onClick={model.accept}>
        {t('dayPlan.accept')}
      </Button>
      <Button tone="quiet" disabled={model.saving} onClick={model.discard}>
        {t('dayPlan.discard')}
      </Button>
    </section>
  );
}

export function DayPlanView({ model }: { model: DayPlanModel }) {
  const { t } = useTranslation();
  return (
    <>
      {model.planning ? <Notice tone="progress">{t('dayPlan.planning')}</Notice> : null}
      {model.changed ? <Notice tone="problem">{t('dayPlan.changed')}</Notice> : null}
      {model.failed ? <Notice tone="problem">{t('dayPlan.failed')}</Notice> : null}
      {model.proposal ? <ProposalView model={model} proposal={model.proposal} /> : null}
    </>
  );
}
