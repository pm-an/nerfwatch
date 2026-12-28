import { useId } from 'react';
import { useTranslation } from 'react-i18next';
import type { CallResponse } from '../api/schema';
import { Button } from '../shared/Button';
import { formatDuration } from '../shared/duration';
import { formatMoment } from '../shared/time';

interface CallListViewProps {
  title: string;
  calls: readonly CallResponse[];
  chosenId: string | undefined;
  onChoose: (callId: string) => void;
}

export function CallListView({ title, calls, chosenId, onChoose }: CallListViewProps) {
  const { t } = useTranslation();
  const titleId = useId();
  return (
    <div className="grid gap-2">
      <h2 id={titleId} className="font-chart text-lead">
        {title}
      </h2>
      <ul aria-labelledby={titleId} className="grid gap-2">
        {calls.length === 0 ? <li className="text-ink-soft">{t('calls.empty')}</li> : null}
        {calls.map((call) => (
          <li key={call.id}>
            <Button
              tone="quiet"
              className={`grid w-full gap-x-3 py-2 text-left ${call.id === chosenId ? 'border-l-8 border-l-ship-preview' : ''}`}
              aria-current={call.id === chosenId}
              onClick={() => {
                onChoose(call.id);
              }}
            >
              <span className="flex flex-wrap items-baseline justify-between gap-x-3">
                <span className="wrap-anywhere">{call.vesselName}</span>
                <span className="text-note">{t('calls.priority', { priority: call.priority })}</span>
              </span>
              <span className="text-note font-normal text-ink-soft">
                {t('calls.wish', { arrival: formatMoment(call.requestedArrival), stay: formatDuration(t, call.stayMinutes) })}
              </span>
            </Button>
          </li>
        ))}
      </ul>
    </div>
  );
}
