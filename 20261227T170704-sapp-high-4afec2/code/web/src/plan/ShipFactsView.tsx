import { useTranslation } from 'react-i18next';
import type { CallResponse } from '../api/schema';
import type { TimeSpan } from '../harbour/tide';
import { formatMoment, formatSpanEnds } from '../time/time';

interface ShipFactsViewProps {
  call: CallResponse;
  passable: readonly TimeSpan[];
}

export function ShipFactsView({ call, passable }: ShipFactsViewProps) {
  const { t } = useTranslation();
  const { plannedBerth: berth, plannedArrival } = call;
  const facts = [
    ...(berth !== null && plannedArrival !== null
      ? [{
          name: t(call.status === 'Planned' ? 'plan.current' : 'plan.former'),
          value: t('plan.suggestion', { berth, arrival: formatMoment(Date.parse(plannedArrival)) }),
        }]
      : []),
    { name: t('plan.requested'), value: formatMoment(Date.parse(call.requestedArrival)) },
    { name: t('plan.stay'), value: t('plan.hours', { hours: Math.floor(call.stayMinutes / 60), minutes: call.stayMinutes % 60 }) },
    { name: t('plan.size'), value: t('calls.size', { length: call.length, draught: call.draught }) },
    { name: t('plan.power'), value: t(call.needsShorePower ? 'plan.needed' : 'plan.notNeeded') },
  ];
  return (
    <dl className="grid grid-cols-[auto_minmax(0,1fr)] gap-x-4 gap-y-1 text-note">
      {facts.map(({ name, value }) => (
        <div key={name} className="col-span-2 grid grid-cols-subgrid">
          <dt className="text-ink-soft">{name}</dt>
          <dd className="wrap-anywhere">{value}</dd>
        </div>
      ))}
      <div className="col-span-2 grid grid-cols-subgrid">
        <dt className="text-ink-soft">{t('plan.passable')}</dt>
        {passable.length === 0 ? <dd>{t('plan.neverPassable')}</dd> : null}
        {passable.map(({ from, to }) => (
          <dd key={from} className="col-start-2">{t('plan.passableSpan', formatSpanEnds(from, to))}</dd>
        ))}
      </div>
    </dl>
  );
}
