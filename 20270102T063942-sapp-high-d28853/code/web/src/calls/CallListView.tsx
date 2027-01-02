import { useId } from 'react';
import { useTranslation } from 'react-i18next';
import type { Call } from '../api/client';
import { Button } from '../shared/Button';
import { formatMoment } from '../shared/time';

interface CallListViewProps {
  title: string;
  calls: readonly Call[];
  selectedId: string | undefined;
  onChoose: (callId: string) => void;
}

export function CallListView({ title, calls, selectedId, onChoose }: CallListViewProps) {
  const { t } = useTranslation();
  const headingId = useId();
  return (
    <div className="grid grid-cols-[minmax(0,1fr)] gap-2">
      <h2 id={headingId} className="font-chart text-lead font-bold">
        {title}
      </h2>
      <ul aria-labelledby={headingId} className="grid grid-cols-[minmax(0,1fr)] gap-2">
        {calls.length === 0 ? <li className="text-ink-soft">{t('calls.empty')}</li> : null}
        {calls.map((call) => (
          <li key={call.id}>
            <Button
              tone="quiet"
              className={`grid w-full py-2 text-left [overflow-wrap:anywhere] ${call.id === selectedId ? 'border-l-8' : ''}`}
              aria-current={call.id === selectedId ? 'true' : undefined}
              onClick={() => { onChoose(call.id); }}
            >
              <span className="font-chart text-lead">{call.vesselName}</span>{' '}
              <span className="text-note">{t('calls.priority', { priority: call.priority })}</span>{' '}
              <span className="text-note font-normal">{t('calls.requested', { time: formatMoment(Date.parse(call.requestedArrival)) })}</span>
            </Button>
          </li>
        ))}
      </ul>
    </div>
  );
}
