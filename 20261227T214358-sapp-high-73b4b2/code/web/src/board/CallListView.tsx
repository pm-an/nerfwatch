import { useId } from 'react';
import { useTranslation } from 'react-i18next';
import type { Call } from '../api/harbour';
import { formatShort } from '../shared/time';

interface CallListViewProps {
  title: string;
  calls: readonly Call[];
  selectedId: string | undefined;
  /** Calls that lost their plan are marked as a problem. */
  problem?: boolean;
  onSelect: (callId: string) => void;
}

function CallEntryView({ call }: { call: Call }) {
  const { t } = useTranslation();
  return (
    <>
      <span className="block font-chart text-lead font-bold">{call.vesselName}</span>{' '}
      <span className="block font-medium">{t('calls.priority', { priority: call.priority })}</span>{' '}
      <span className="block text-note text-ink-soft">
        {t('calls.asks', { arrival: formatShort(Date.parse(call.requestedArrival)), hours: Math.round(call.stayMinutes / 6) / 10 })}
      </span>{' '}
      <span className="block text-note text-ink-soft">
        {t('calls.ship', { length: call.length, draught: call.draught })}{' '}
        {call.needsShorePower ? t('calls.power') : null}
      </span>
    </>
  );
}

export function CallListView({ title, calls, selectedId, problem = false, onSelect }: CallListViewProps) {
  const { t } = useTranslation();
  const headingId = useId();
  return (
    <section className="min-w-0">
      <h2 id={headingId} className="mb-1 font-chart text-lead">
        {title}
      </h2>
      <ul aria-labelledby={headingId} className="grid gap-2">
        {calls.length === 0 ? <li className="text-ink-soft">{t('calls.empty')}</li> : null}
        {calls.map((call) => (
          <li key={call.id}>
            <button
              type="button"
              aria-current={call.id === selectedId ? 'true' : undefined}
              className={`w-full cursor-pointer rounded-chart border-l-4 bg-paper-raised px-3 py-2 text-left wrap-anywhere transition-colors hover:bg-water-shallow aria-[current]:bg-water-shallow aria-[current]:ring-2 aria-[current]:ring-ink ${problem ? 'border-problem' : 'border-ship'}`}
              onClick={() => {
                onSelect(call.id);
              }}
            >
              <CallEntryView call={call} />
            </button>
          </li>
        ))}
      </ul>
    </section>
  );
}
