import { useId } from 'react';
import { useTranslation } from 'react-i18next';
import type { CallResponse } from '../api/schema';
import { formatTime } from '../shared/time';

interface CallListViewProps {
  title: string;
  calls: readonly CallResponse[];
  chosenId: string | undefined;
  choose: (callId: string) => void;
}

function CallEntryView({ call }: { call: CallResponse }) {
  const { t } = useTranslation();
  const [hours, minutes] = [Math.floor(call.stayMinutes / 60), call.stayMinutes % 60];
  const stay = t(minutes === 0 ? 'calls.hours' : 'calls.hoursMinutes', { hours, minutes });
  return (
    <>
      <span className="flex items-baseline justify-between gap-3">
        <span className="min-w-0 font-chart text-lead wrap-anywhere">{call.vesselName}</span>{' '}
        <span className="shrink-0 font-semibold">{t('calls.priority', { priority: call.priority })}</span>
      </span>{' '}
      <span className="block text-ink-soft">{t('calls.wanted', { arrival: formatTime(Date.parse(call.requestedArrival)), stay })}</span>{' '}
      <span className="block text-ink-soft wrap-anywhere">{t('calls.size', { length: call.length, draught: call.draught })}</span>
      {call.needsShorePower ? <span className="block text-ink-soft">{t('calls.power')}</span> : null}
      {call.status === 'NeedsReplan' && call.plannedBerth !== null && call.plannedArrival !== null ? (
        <span className="block text-problem">
          {t('calls.before', { berth: call.plannedBerth, arrival: formatTime(Date.parse(call.plannedArrival)) })}
        </span>
      ) : null}
    </>
  );
}

export function CallListView({ title, calls, chosenId, choose }: CallListViewProps) {
  const { t } = useTranslation();
  const headingId = useId();
  return (
    <div className="grid content-start gap-2">
      <h2 id={headingId} className="font-chart text-lead">
        {title}
      </h2>
      <ul aria-labelledby={headingId} className="grid gap-2 text-note">
        {calls.length === 0 ? <li className="border border-dashed border-ink-soft px-3 py-4 text-ink-soft">{t('calls.empty')}</li> : null}
        {calls.map((call) => (
          <li key={call.id}>
            <button
              type="button"
              aria-current={call.id === chosenId ? 'true' : undefined}
              onClick={() => {
                choose(call.id);
              }}
              className={`w-full cursor-pointer rounded-chart border border-l-4 bg-paper-raised px-3 py-2 text-left transition-colors hover:bg-water-shallow aria-[current]:bg-water-shallow ${
                call.status === 'NeedsReplan' ? 'border-problem' : 'border-ink-soft aria-[current]:border-ink'
              }`}
            >
              <CallEntryView call={call} />
            </button>
          </li>
        ))}
      </ul>
    </div>
  );
}
