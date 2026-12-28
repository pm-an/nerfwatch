import { useId, type Ref } from 'react';
import { useTranslation } from 'react-i18next';
import { formatStamp } from '../harbour/time';
import { Button } from '../shared/Button';
import { Notice } from '../shared/Notice';
import type { useDayPlanBehavior } from './useDayPlanBehavior';

type DayPlanViewProps = Omit<ReturnType<typeof useDayPlanBehavior>, 'sectionRef' | 'headingRef'> & {
  sectionRef: Ref<HTMLDivElement>;
  headingRef: Ref<HTMLHeadingElement>;
};

function ProposalView({ proposal, headingRef, saving, accept, discard }: Omit<DayPlanViewProps, 'sectionRef'>) {
  const { t } = useTranslation();
  const titleId = useId();
  const staysId = useId();
  const leftOutId = useId();
  if (!proposal) {
    return null;
  }

  return (
    <section aria-labelledby={titleId} className="grid gap-3 rounded-chart border border-ship-preview bg-paper-raised p-3">
      <h2 id={titleId} ref={headingRef} tabIndex={-1} className="font-chart text-title">
        {t('dayPlan.title')}
      </h2>
      <h3 id={staysId} className="font-medium">
        {t('dayPlan.proposed')}
      </h3>
      <ul aria-labelledby={staysId} className="grid gap-1">
        {proposal.stays.length === 0 ? <li className="text-ink-soft italic">{t('calls.empty')}</li> : null}
        {proposal.stays.map((stay) => (
          <li key={stay.callId} className="border-l-4 border-ship-preview pl-2 wrap-anywhere">
            {t('board.stay', { vessel: stay.vessel, berth: stay.berth, arrival: formatStamp(t, stay.arrival) })}
          </li>
        ))}
      </ul>
      {proposal.leftOut.length > 0 ? (
        <>
          <h3 id={leftOutId} className="font-medium">
            {t('dayPlan.leftOut')}
          </h3>
          <ul aria-labelledby={leftOutId} className="grid gap-1">
            {proposal.leftOut.map((call) => (
              <li key={call.id} className="border-l-4 border-problem pl-2 wrap-anywhere">
                {call.vessel}
              </li>
            ))}
          </ul>
        </>
      ) : null}
      <div className="flex flex-wrap gap-2">
        <Button onClick={accept} disabled={saving || proposal.stays.length === 0}>
          {t('dayPlan.accept')}
        </Button>
        <Button tone="quiet" onClick={discard} disabled={saving}>
          {t('dayPlan.discard')}
        </Button>
      </div>
    </section>
  );
}

export function DayPlanView({ sectionRef, headingRef, ...props }: DayPlanViewProps) {
  const { t } = useTranslation();
  return (
    <div ref={sectionRef} tabIndex={-1} className="grid gap-3">
      <Button onClick={props.propose} disabled={!props.canPropose}>
        {t('dayPlan.open')}
      </Button>
      {props.planning ? <Notice tone="progress">{t('dayPlan.planning')}</Notice> : null}
      {props.failure ? <Notice tone="problem">{t(`dayPlan.${props.failure}`)}</Notice> : null}
      <ProposalView {...props} headingRef={headingRef} />
    </div>
  );
}
