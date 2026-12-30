import { useTranslation } from 'react-i18next';
import type { Call } from '../api/client';
import { Button } from '../shared/Button';
import { formatTime, hoursOf } from '../shared/time';

interface CallListProps {
  title: string;
  calls: Call[];
  selectedId: string | undefined;
  onChoose: (callId: string) => void;
}

export function CallListView({ title, calls, selectedId, onChoose }: CallListProps) {
  const { t } = useTranslation();
  return (
    <div className="grid grid-cols-[minmax(0,1fr)] content-start gap-2">
      <h2 className="border-b border-ink-soft font-chart text-lead">{title}</h2>
      <ul aria-label={title} className="grid grid-cols-[minmax(0,1fr)] gap-2">
        {calls.map((call) => (
          <li key={call.id}>
            <Button
              tone="quiet"
              className="grid w-full gap-x-3 py-2 text-left [overflow-wrap:anywhere] aria-[current]:border-2 aria-[current]:border-ink"
              aria-current={call.id === selectedId ? 'true' : undefined}
              onClick={() => {
                onChoose(call.id);
              }}
            >
              <span>{call.vesselName}</span>
              <span className="flex flex-wrap gap-x-3 text-note font-normal text-ink-soft">
                <span>{t('calls.priority', { priority: call.priority })}</span>
                <span>{t('calls.requested', { time: formatTime(call.requestedArrival) })}</span>
                <span>{t('calls.hours', { hours: hoursOf(call.stayMinutes) })}</span>
              </span>
            </Button>
          </li>
        ))}
        {calls.length === 0 ? <li className="text-ink-soft">{t('calls.empty')}</li> : null}
      </ul>
    </div>
  );
}
