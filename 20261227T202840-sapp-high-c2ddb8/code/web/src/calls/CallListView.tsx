import type { TFunction } from 'i18next';
import { useId } from 'react';
import { useTranslation } from 'react-i18next';
import type { Call } from '../api/client';
import { formatMoment } from '../shared/time';
import './calls.css';

interface CallListProps {
  title: string;
  calls: readonly Call[];
  chosen: Call | null;
  choose: (call: Call) => void;
}

export function CallListView({ title, calls, chosen, choose }: CallListProps) {
  const { t } = useTranslation();
  const titleId = useId();
  return (
    <div>
      <h2 id={titleId} className="mb-2 font-chart text-lead">
        {title}
      </h2>
      <ul aria-labelledby={titleId} className="grid gap-2">
        {calls.length === 0 ? <li className="text-ink-soft">{t('calls.empty')}</li> : null}
        {calls.map((call) => (
          <li key={call.id}>
            <button type="button" className="call-entry" aria-current={call.id === chosen?.id} onClick={() => { choose(call); }}>
              <span className="flex flex-wrap items-baseline justify-between gap-x-3">
                <span className="font-chart text-lead">{call.vesselName}</span>
                <span className="font-medium">{t('calls.priority', { priority: call.priority })}</span>
              </span>
              <span>{t('calls.requested', { arrival: formatMoment(Date.parse(call.requestedArrival)) })}</span>
              <span className="text-note text-ink-soft">{callFacts(t, call)}</span>
            </button>
          </li>
        ))}
      </ul>
    </div>
  );
}

export function callFacts(t: TFunction, { length, draught, stayMinutes, needsShorePower }: Call): string {
  const hours = Math.floor(stayMinutes / 60);
  const minutes = stayMinutes % 60;
  const stay = t(minutes === 0 ? 'calls.hours' : 'calls.hoursMinutes', { hours, minutes });
  const facts = t('calls.facts', { length, draught, stay });
  return needsShorePower ? `${facts}, ${t('calls.power')}` : facts;
}
