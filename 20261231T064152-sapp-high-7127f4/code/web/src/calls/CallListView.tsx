import type { TFunction } from 'i18next';
import { useId } from 'react';
import { useTranslation } from 'react-i18next';
import type { CallResponse } from '../api/schema';
import { Button } from '../shared/Button';
import { callElementId } from '../shared/focus';
import { formatMoment } from '../shared/time';

interface CallListProps {
  title: string;
  calls: readonly CallResponse[];
  selectedId: string | undefined;
  onChoose: (callId: string) => void;
}

export function CallListView({ title, calls, selectedId, onChoose }: CallListProps) {
  const { t } = useTranslation();
  const titleId = useId();
  return (
    <section className="grid gap-2">
      <h2 id={titleId} className="font-chart text-lead">
        {title}
      </h2>
      <ul aria-labelledby={titleId} className="grid gap-2">
        {calls.length === 0 ? <li className="border border-dashed border-ink-soft px-4 py-3 text-ink-soft">{t('calls.empty')}</li> : null}
        {calls.map((call) => (
          <li key={call.id}>
            <Button
              id={callElementId(call.id)}
              tone="quiet"
              className="w-full py-2 text-left aria-pressed:border-l-8 aria-pressed:border-ship-preview"
              aria-pressed={call.id === selectedId}
              onClick={() => {
                onChoose(call.id);
              }}
            >
              <CallFacts call={call} />
            </Button>
          </li>
        ))}
      </ul>
    </section>
  );
}

function CallFacts({ call }: { call: CallResponse }) {
  const { t } = useTranslation();
  const size = t('calls.size', { length: call.length, draught: call.draught });
  return (
    <>
      <span className="flex flex-wrap items-baseline justify-between gap-x-3">
        <span className="font-chart text-lead wrap-anywhere">{call.vesselName}</span>{' '}
        <span className="text-note">{t('calls.priority', { priority: call.priority })}</span>
      </span>{' '}
      <span className="block text-note text-ink-soft">
        {t('calls.wish', { arrival: formatMoment(new Date(call.requestedArrival)), stay: formatStay(t, call.stayMinutes) })}
      </span>{' '}
      <span className="block text-note text-ink-soft">{call.needsShorePower ? `${size}, ${t('calls.power')}` : size}</span>
      {call.status === 'NeedsReplan' && call.plannedArrival !== null ? (
        <>
          {' '}
          <span className="block text-note text-problem">
            {t('calls.formerPlan', { berth: call.plannedBerth, arrival: formatMoment(new Date(call.plannedArrival)) })}
          </span>
        </>
      ) : null}
    </>
  );
}

function formatStay(t: TFunction, stayMinutes: number): string {
  const hours = Math.floor(stayMinutes / 60);
  const minutes = stayMinutes % 60;
  if (hours === 0) {
    return t('calls.minutes', { minutes });
  }
  return minutes === 0 ? t('calls.hours', { hours }) : t('calls.hoursAndMinutes', { hours, minutes });
}
