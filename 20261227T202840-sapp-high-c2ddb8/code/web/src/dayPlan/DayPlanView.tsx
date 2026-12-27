import { useId } from 'react';
import { useTranslation } from 'react-i18next';
import { Button } from '../shared/Button';
import { Notice } from '../shared/Notice';
import { formatMoment } from '../shared/time';
import type { DayPlanBehavior } from './useDayPlanBehavior';

export function DayPlanView({ proposal, problem, isPlanning, isSaving, accept, discard }: DayPlanBehavior) {
  const { t } = useTranslation();
  return (
    <>
      {isPlanning ? <Notice tone="progress">{t('dayPlan.planning')}</Notice> : null}
      {problem ? <Notice tone="problem">{t(problem === 'changed' ? 'dayPlan.changed' : 'dayPlan.failed')}</Notice> : null}
      {proposal ? <ProposalView proposal={proposal} isSaving={isSaving} accept={accept} discard={discard} /> : null}
    </>
  );
}

type ProposalProps = Pick<DayPlanBehavior, 'isSaving' | 'accept' | 'discard'> & { proposal: NonNullable<DayPlanBehavior['proposal']> };

function ProposalView({ proposal: { stays, leftOut }, isSaving, accept, discard }: ProposalProps) {
  const { t } = useTranslation();
  const id = useId();
  return (
    <section aria-labelledby={id} className="panel">
      <h2 id={id} className="font-chart text-title">
        {t('dayPlan.title')}
      </h2>
      <div>
        <h3 id={`${id}-stays`} className="font-medium">
          {t('dayPlan.proposed')}
        </h3>
        <ul aria-labelledby={`${id}-stays`} className="grid gap-1">
          {stays.map(({ call, stay }) => (
            <li key={call.id}>
              {t('board.stay', { vessel: call.vesselName, berth: stay.berth, arrival: formatMoment(Date.parse(stay.arrival)) })}
            </li>
          ))}
        </ul>
        {stays.length === 0 ? <p className="text-ink-soft">{t('calls.empty')}</p> : null}
      </div>
      {leftOut.length > 0 ? (
        <div>
          <h3 id={`${id}-left-out`} className="font-medium">
            {t('dayPlan.leftOut')}
          </h3>
          <ul aria-labelledby={`${id}-left-out`} className="grid gap-1">
            {leftOut.map((call) => (
              <li key={call.id}>{call.vesselName}</li>
            ))}
          </ul>
        </div>
      ) : null}
      <div className="flex flex-wrap gap-2">
        <Button onClick={accept} disabled={isSaving || stays.length === 0}>
          {t('dayPlan.accept')}
        </Button>
        <Button tone="quiet" onClick={discard} disabled={isSaving}>
          {t('dayPlan.discard')}
        </Button>
      </div>
    </section>
  );
}
