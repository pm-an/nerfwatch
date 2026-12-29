import { useId, type Ref } from 'react';
import { useTranslation } from 'react-i18next';
import type { Call, DayPlan } from '../api/client';
import { Button } from '../shared/Button';
import { formatMoment } from '../time';
import type { DayPlanBehavior } from './useDayPlanBehavior';

interface DayPlanViewProps {
  dayPlan: DayPlanBehavior;
  headingRef: Ref<HTMLHeadingElement>;
  proposal: DayPlan;
  calls: readonly Call[];
}

function ListView({ title, items, tone = '' }: { title: string; items: { key: string; text: string }[]; tone?: string }) {
  const headingId = useId();
  return (
    <div>
      <h3 id={headingId} className={`font-medium ${tone}`}>
        {title}
      </h3>
      <ul aria-labelledby={headingId} className="wrap-anywhere">
        {items.map((item) => (
          <li key={item.key} className="border-b border-paper-edge py-1">
            {item.text}
          </li>
        ))}
      </ul>
    </div>
  );
}

export function DayPlanView({ dayPlan, headingRef, proposal, calls }: DayPlanViewProps) {
  const { t } = useTranslation();
  const titleId = useId();
  const nameOf = (id: string) => calls.find((call) => call.id === id)?.vesselName ?? id;
  const stays = [...proposal.stays]
    .sort((left, right) => Date.parse(left.arrival) - Date.parse(right.arrival))
    .map(({ callId, berth, arrival }) => ({
      key: callId,
      text: t('board.stay', { vessel: nameOf(callId), berth, arrival: formatMoment(Date.parse(arrival)) }),
    }));

  return (
    <section aria-labelledby={titleId} className="grid min-w-0 gap-3 border-2 border-dashed border-ship-preview bg-paper-raised p-3">
      <h2 id={titleId} ref={headingRef} tabIndex={-1} className="font-chart text-title">
        {t('dayPlan.title')}
      </h2>
      <ListView title={t('dayPlan.proposed')} items={stays} />
      {proposal.leftOut.length > 0 ? (
        <ListView title={t('dayPlan.leftOut')} items={proposal.leftOut.map((id) => ({ key: id, text: nameOf(id) }))} tone="text-problem" />
      ) : null}
      <div className="flex flex-wrap gap-2">
        <Button onClick={dayPlan.accept} disabled={dayPlan.saving || proposal.stays.length === 0}>
          {t('dayPlan.accept')}
        </Button>
        <Button tone="quiet" onClick={dayPlan.discard}>
          {t('dayPlan.discard')}
        </Button>
      </div>
    </section>
  );
}
