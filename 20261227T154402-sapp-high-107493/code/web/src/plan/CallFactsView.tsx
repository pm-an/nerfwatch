import { useTranslation } from 'react-i18next';
import type { Call } from '../api/client';
import { durationText } from '../calls/duration';
import type { Window } from '../chart/water';
import { formatMoment } from '../time';

export function CallFactsView({ call, windows }: { call: Call; windows: Window[] }) {
  const { t } = useTranslation();
  const facts = [
    ['plan.facts.status', t(`plan.status.${call.status}`)],
    ['plan.facts.requested', formatMoment(Date.parse(call.requestedArrival))],
    ['plan.facts.stay', durationText(call.stayMinutes, t)],
    ['plan.facts.length', t('plan.metres', { value: call.length })],
    ['plan.facts.draught', t('plan.metres', { value: call.draught })],
    ['plan.facts.power', t(call.needsShorePower ? 'plan.needed' : 'plan.notNeeded')],
  ] as const;
  const plan = call.plannedBerth !== null && call.plannedArrival !== null
    ? { berth: call.plannedBerth, arrival: formatMoment(Date.parse(call.plannedArrival)) }
    : null;
  return (
    <>
      {plan ? <p className="font-semibold">{t(call.status === 'Planned' ? 'plan.current' : 'plan.previous', plan)}</p> : null}
      <dl className="grid grid-cols-[auto_minmax(0,1fr)] gap-x-4 text-note">
        {facts.map(([label, value]) => (
          <div key={label} className="contents">
            <dt className="text-ink-soft">{t(label)}</dt>
            <dd className="wrap-anywhere">{value}</dd>
          </div>
        ))}
      </dl>
      <div>
        <h3 className="font-semibold">{t('plan.windows')}</h3>
        <ul className="text-note">
          {windows.length === 0 ? <li>{t('plan.noWindow')}</li> : null}
          {windows.map((window) => (
            <li key={window.from}>{t('plan.window', { from: formatMoment(window.from), to: formatMoment(window.to) })}</li>
          ))}
        </ul>
      </div>
    </>
  );
}
