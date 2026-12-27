import { useId } from 'react';
import { useTranslation } from 'react-i18next';
import { Button } from '../shared/Button';
import { focusOnMount } from '../shared/focus';
import { formatMoment } from '../shared/time';
import type { Proposal } from './useDayPlanBehavior';

interface DayPlanViewProps {
  proposal: Proposal;
  saving: boolean;
  onAccept: () => void;
  onDiscard: () => void;
}

export function DayPlanView({ proposal, saving, onAccept, onDiscard }: DayPlanViewProps) {
  const { t } = useTranslation();
  const titleId = useId();
  const proposedId = useId();
  const leftOutId = useId();
  return (
    <section
      aria-labelledby={titleId}
      className="grid grid-cols-[minmax(0,1fr)] content-start gap-3 border-2 border-dashed border-ship-preview bg-paper-raised p-4"
    >
      <h2 id={titleId} ref={focusOnMount} tabIndex={-1} className="font-chart text-title">
        {t('dayPlan.title')}
      </h2>
      <h3 id={proposedId} className="font-chart font-semibold">
        {t('dayPlan.proposed')}
      </h3>
      <ol aria-labelledby={proposedId} className="grid grid-cols-[minmax(0,1fr)] gap-1">
        {proposal.stays.map(({ call, berth, arrival }) => (
          <li key={call.id} className="border-b border-paper-edge break-all">
            {t('board.stay', { vessel: call.vesselName, berth, arrival: formatMoment(arrival) })}
          </li>
        ))}
      </ol>
      {proposal.leftOut.length === 0 ? null : (
        <>
          <h3 id={leftOutId} className="font-chart font-semibold text-problem">
            {t('dayPlan.leftOut')}
          </h3>
          <ul aria-labelledby={leftOutId} className="grid grid-cols-[minmax(0,1fr)]">
            {proposal.leftOut.map((call) => (
              <li key={call.id} className="break-all">
                {call.vesselName}
              </li>
            ))}
          </ul>
        </>
      )}
      <div className="flex flex-wrap gap-2">
        <Button onClick={onAccept} disabled={saving || proposal.stays.length === 0}>
          {t('dayPlan.accept')}
        </Button>
        <Button tone="quiet" onClick={onDiscard} disabled={saving}>
          {t('dayPlan.discard')}
        </Button>
      </div>
    </section>
  );
}
