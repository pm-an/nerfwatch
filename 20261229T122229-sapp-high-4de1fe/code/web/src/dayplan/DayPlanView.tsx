import { useId } from 'react';
import { useTranslation } from 'react-i18next';
import { Button } from '../shared/Button';
import { focusOnMount } from '../shared/focus';
import { Notice } from '../shared/Notice';
import { formatTime } from '../shared/time';
import type { DayPlanModel } from './useDayPlanBehavior';

type ProposalViewProps = Pick<DayPlanModel, 'saving' | 'accept' | 'discard'> & {
  proposal: NonNullable<DayPlanModel['proposal']>;
};

function ProposalView({ proposal, saving, accept, discard }: ProposalViewProps) {
  const { t } = useTranslation();
  const titleId = useId();
  const stayTitleId = useId();
  const leftTitleId = useId();
  return (
    <section aria-labelledby={titleId} className="grid gap-3 rounded-chart border-2 border-dashed border-ship-preview bg-paper-raised p-3 wrap-anywhere">
      <h2 id={titleId} ref={focusOnMount} tabIndex={-1} className="font-chart text-lead font-bold">
        {t('dayPlan.title')}
      </h2>
      <p className="text-note">{t('dayPlan.cost', { cost: proposal.plan.cost })}</p>
      <h3 id={stayTitleId} className="font-chart font-bold">
        {t('dayPlan.proposed')}
      </h3>
      <ul aria-labelledby={stayTitleId}>
        {proposal.stays.map((stay) => (
          <li key={stay.call.id} className="border-b border-paper-edge py-1">
            {t('board.stay', { vessel: stay.call.vesselName, berth: stay.berth, arrival: formatTime(stay.arrival) })}
          </li>
        ))}
      </ul>
      {proposal.stays.length === 0 ? <p className="italic">{t('dayPlan.noStays')}</p> : null}
      {proposal.leftOut.length > 0 ? (
        <>
          <h3 id={leftTitleId} className="font-chart font-bold">
            {t('dayPlan.leftOut')}
          </h3>
          <ul aria-labelledby={leftTitleId}>
            {proposal.leftOut.map((call) => (
              <li key={call.id}>{call.name}</li>
            ))}
          </ul>
        </>
      ) : null}
      <div className="flex flex-wrap gap-2">
        <Button onClick={accept} disabled={saving || proposal.plan.stays.length === 0}>
          {t('dayPlan.accept')}
        </Button>
        <Button tone="quiet" onClick={discard} disabled={saving}>
          {t('dayPlan.discard')}
        </Button>
      </div>
    </section>
  );
}

export function DayPlanView({ empty, ...model }: DayPlanModel & { empty: boolean }) {
  const { t } = useTranslation();
  return (
    <div className="grid gap-3">
      <Button onClick={model.ask} disabled={empty || model.planning || model.saving}>
        {t('dayPlan.open')}
      </Button>
      {model.planning ? <Notice tone="progress">{t('dayPlan.planning')}</Notice> : null}
      {model.changed ? <Notice tone="problem">{t('dayPlan.changed')}</Notice> : null}
      {model.failed ? <Notice tone="problem">{t('dayPlan.failed')}</Notice> : null}
      {model.proposal ? <ProposalView {...model} proposal={model.proposal} /> : null}
    </div>
  );
}
