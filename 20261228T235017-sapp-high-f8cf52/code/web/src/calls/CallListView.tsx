import { useId } from 'react';
import { useTranslation } from 'react-i18next';
import type { Call } from '../api/client';
import { formatMoment } from '../time';

interface CallListViewProps {
  title: 'calls.waiting' | 'calls.replan';
  calls: readonly Call[];
  selectedId: string | undefined;
  onSelect: (callId: string) => void;
}

export function CallListView({ title, calls, selectedId, onSelect }: CallListViewProps) {
  const { t } = useTranslation();
  const headingId = useId();
  return (
    <section className="min-w-0">
      <h2 id={headingId} className="border-b border-ink pb-1 font-chart text-lead">
        {t(title)}
      </h2>
      <ul aria-labelledby={headingId}>
        {calls.length === 0 ? <li className="py-2 text-note text-ink-soft">{t('calls.empty')}</li> : null}
        {calls.map((call) => (
          <li key={call.id} className="border-b border-paper-edge">
            <button
              type="button"
              id={`call-${call.id}`}
              className="grid min-h-11 w-full cursor-pointer gap-x-3 px-2 py-2 text-left hover:bg-water-shallow aria-current:bg-water-shallow"
              aria-current={call.id === selectedId ? 'true' : undefined}
              onClick={() => {
                onSelect(call.id);
              }}
            >
              <span className="min-w-0 wrap-anywhere font-medium">{call.vesselName}</span>
              <span className="flex flex-wrap gap-x-3 text-note text-ink-soft">
                <span>{t('calls.priority', { priority: call.priority })}</span>
                <span>{t('calls.requested', { time: formatMoment(Date.parse(call.requestedArrival)) })}</span>
              </span>
            </button>
          </li>
        ))}
      </ul>
    </section>
  );
}
