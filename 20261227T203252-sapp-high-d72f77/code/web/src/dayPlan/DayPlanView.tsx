import { useId } from 'react';
import { useTranslation } from 'react-i18next';
import { Button } from '../shared/Button';
import { formatMoment } from '../time';
import type { DayPlanBehavior, Proposal } from './useDayPlanBehavior';

type DayPlanViewProps = Pick<DayPlanBehavior, 'saving' | 'accept' | 'discard'> & { proposal: Proposal };

// Outside the component, so that React calls it only when the heading appears.
const takeFocus = (heading: HTMLHeadingElement | null) => heading?.focus();

export function DayPlanView({ proposal, saving, accept, discard }: DayPlanViewProps) {
  const { t } = useTranslation();
  const headingId = useId();
  const proposedId = useId();
  const leftOutId = useId();
  return (
    <section aria-labelledby={headingId} className="panel grid gap-3 border border-dashed border-ship-preview bg-paper-raised p-4">
      <h2 id={headingId} ref={takeFocus} tabIndex={-1} className="font-chart text-title">
        {t('dayPlan.title')}
      </h2>
      <h3 id={proposedId} className="font-chart text-lead">
        {t('dayPlan.proposed')}
      </h3>
      <ul aria-labelledby={proposedId} className="grid grid-cols-1 gap-1 [overflow-wrap:anywhere]">
        {proposal.stays.map((stay) => (
          <li key={stay.callId}>{t('board.stay', { vessel: stay.vessel, berth: stay.berth, arrival: formatMoment(stay.arrival) })}</li>
        ))}
      </ul>
      {proposal.stays.length === 0 ? <p className="text-ink-soft">{t('calls.empty')}</p> : null}
      {proposal.leftOut.length > 0 ? (
        <>
          <h3 id={leftOutId} className="font-chart text-lead text-problem">
            {t('dayPlan.leftOut')}
          </h3>
          <ul aria-labelledby={leftOutId} className="grid grid-cols-1 gap-1 [overflow-wrap:anywhere]">
            {proposal.leftOut.map((call) => (
              <li key={call.id}>{call.vessel}</li>
            ))}
          </ul>
        </>
      ) : null}
      <div className="flex flex-wrap gap-3">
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
