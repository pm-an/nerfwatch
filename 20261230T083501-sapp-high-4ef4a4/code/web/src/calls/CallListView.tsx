import { useId } from 'react';
import { useTranslation } from 'react-i18next';
import type { Call } from '../api/client';
import { formatTime } from '../shared/time';

interface CallListViewProps {
  title: string;
  calls: Call[];
  chosenId: string | undefined;
  onChoose: (callId: string) => void;
}

export function CallListView({ title, calls, chosenId, onChoose }: CallListViewProps) {
  const { t } = useTranslation();
  const titleId = useId();
  return (
    <section className="grid gap-2">
      <h2 id={titleId} className="font-chart text-lead">
        {title}
      </h2>
      <ul aria-labelledby={titleId} className="grid gap-2">
        {calls.map((call) => (
          <li key={call.id}>
            <button
              type="button"
              aria-current={call.id === chosenId ? 'true' : undefined}
              className="grid min-h-11 w-full cursor-pointer gap-1 rounded-chart border border-paper-edge bg-paper-raised px-3 py-2 text-left transition-colors hover:bg-water-shallow aria-current:border-ink aria-current:bg-water-shallow"
              onClick={() => {
                onChoose(call.id);
              }}
            >
              <span className="flex flex-wrap justify-between gap-x-3">
                <span className="min-w-0 font-medium wrap-anywhere">{call.vesselName}</span>
                <span className="text-note">{t('calls.priority', { priority: call.priority })}</span>
              </span>
              <span className="text-note">
                {t('calls.summary', { arrival: formatTime(Date.parse(call.requestedArrival)), hours: call.stayMinutes / 60, draught: call.draught })}
              </span>
            </button>
          </li>
        ))}
        {calls.length === 0 ? <li className="text-ink-soft">{t('calls.empty')}</li> : null}
      </ul>
    </section>
  );
}
