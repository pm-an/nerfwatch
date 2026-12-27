import { useId } from 'react';
import { useTranslation } from 'react-i18next';
import type { CallResponse } from '../api/schema';
import { Button } from '../shared/Button';
import { formatTime, HOUR, MINUTE } from '../time';

interface CallListViewProps {
  title: string;
  calls: readonly CallResponse[];
  selectedId: string | undefined;
  onChoose: (callId: string) => void;
}

export function CallListView({ title, calls, selectedId, onChoose }: CallListViewProps) {
  const { t } = useTranslation();
  const titleId = useId();
  return (
    <div className="grid gap-2">
      <h2 id={titleId} className="border-b border-ink-soft font-chart text-lead">
        {title}
      </h2>
      {calls.length === 0 ? <p className="text-note text-ink-soft">{t('calls.empty')}</p> : null}
      <ul aria-labelledby={titleId} className="grid gap-1">
        {calls.map((call) => (
          <li key={call.id}>
            <Button
              tone="quiet"
              aria-pressed={call.id === selectedId}
              className="w-full py-2 text-left aria-pressed:border-2 aria-pressed:border-ship aria-pressed:bg-water-shallow"
              onClick={() => {
                onChoose(call.id);
              }}
            >
              <span className="block wrap-anywhere">{call.vesselName}</span>
              <span className="block text-note font-normal text-ink-soft">
                {t('calls.priority', { priority: call.priority })}
              </span>
              <span className="block text-note font-normal text-ink-soft">
                {t('calls.request', {
                  arrival: formatTime(Date.parse(call.requestedArrival)),
                  hours: (call.stayMinutes * MINUTE) / HOUR,
                })}
              </span>
            </Button>
          </li>
        ))}
      </ul>
    </div>
  );
}
