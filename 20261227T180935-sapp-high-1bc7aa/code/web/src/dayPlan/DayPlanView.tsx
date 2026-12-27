import { useId, type Ref } from 'react';
import { useTranslation } from 'react-i18next';
import type { CallResponse } from '../api/schema';
import { Button } from '../shared/Button';
import { formatMoment } from '../shared/time';
import type { useDayPlanBehavior } from './useDayPlanBehavior';

interface DayPlanViewProps {
  dayPlan: ReturnType<typeof useDayPlanBehavior>;
  headingRef: Ref<HTMLHeadingElement>;
}

interface ShipListViewProps {
  title: string;
  tone?: string;
  ships: { id: string; text: string }[];
}

function ShipListView({ title, tone = '', ships }: ShipListViewProps) {
  const id = useId();
  return (
    <>
      <h3 id={id} className={`font-medium ${tone}`}>
        {title}
      </h3>
      <ul aria-labelledby={id} className="grid gap-1">
        {ships.map((ship) => (
          <li key={ship.id} className="wrap-anywhere">
            {ship.text}
          </li>
        ))}
      </ul>
    </>
  );
}

export function DayPlanView({ dayPlan, headingRef }: DayPlanViewProps) {
  const { t } = useTranslation();
  const id = useId();
  const { proposal } = dayPlan;
  if (!proposal) {
    return null;
  }
  const { stays, leftOut } = proposal;
  const nameOf = (call: CallResponse | undefined) => call?.vesselName ?? t('dayPlan.unknownShip');
  return (
    <section aria-labelledby={id} className="grid gap-4 border-2 border-dashed border-ship-preview bg-paper-raised p-4">
      <h2 id={id} ref={headingRef} tabIndex={-1} className="font-chart text-lead">
        {t('dayPlan.title')}
      </h2>
      <div className="grid gap-1">
        <ShipListView
          title={t('dayPlan.proposed')}
          ships={stays.map(({ callId, call, berth, arrival }) => ({
            id: callId,
            text: t('board.stay', { vessel: nameOf(call), berth, arrival: formatMoment(arrival) }),
          }))}
        />
        {stays.length === 0 ? <p>{t('dayPlan.none')}</p> : null}
      </div>
      {leftOut.length > 0 ? (
        <div className="grid gap-1">
          <ShipListView title={t('dayPlan.leftOut')} tone="text-problem" ships={leftOut.map((left) => ({ id: left.id, text: nameOf(left.call) }))} />
        </div>
      ) : null}
      <p className="text-note text-ink-soft">{t('dayPlan.cost', { cost: proposal.cost })}</p>
      <div className="flex flex-wrap gap-2">
        <Button disabled={dayPlan.isSaving || stays.length === 0} onClick={dayPlan.accept}>
          {t('dayPlan.accept')}
        </Button>
        <Button tone="quiet" disabled={dayPlan.isSaving} onClick={dayPlan.discard}>
          {t('dayPlan.discard')}
        </Button>
      </div>
    </section>
  );
}
