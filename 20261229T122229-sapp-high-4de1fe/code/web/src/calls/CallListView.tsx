import { useId } from 'react';
import { useTranslation } from 'react-i18next';
import type { Call } from '../api/client';
import { formatTime, parseTime } from '../shared/time';

interface CallListViewProps {
  title: string;
  calls: readonly Call[];
  chosenId: string | undefined;
  onChoose: (callId: string) => void;
}

export function CallListView({ title, calls, chosenId, onChoose }: CallListViewProps) {
  const { t } = useTranslation();
  const titleId = useId();
  return (
    <div>
      <h2 id={titleId} className="border-b-2 border-ink font-chart text-lead font-bold">
        {title}
      </h2>
      <ul aria-labelledby={titleId}>
        {calls.length === 0 ? <li className="py-2 text-ink-soft italic">{t('calls.empty')}</li> : null}
        {calls.map((call) => (
          <li key={call.id} className="border-b border-paper-edge">
            <button
              type="button"
              data-call={call.id}
              aria-current={call.id === chosenId}
              className="grid min-h-11 w-full cursor-pointer gap-x-3 px-2 py-2 text-left wrap-anywhere transition-colors hover:bg-water-shallow aria-[current=true]:bg-water-shallow"
              onClick={() => {
                onChoose(call.id);
              }}
            >
              <span className="font-chart font-semibold">{call.vesselName}</span>{' '}
              <span className="flex flex-wrap justify-between gap-x-3 text-note">
                <span>{t('calls.priority', { priority: call.priority })}</span>{' '}
                <span>{t('calls.requested', { time: formatTime(parseTime(call.requestedArrival) ?? 0) })}</span>{' '}
                <span>{t('calls.stayLength', { hours: Math.floor(call.stayMinutes / 60), minutes: call.stayMinutes % 60 })}</span>
              </span>
            </button>
          </li>
        ))}
      </ul>
    </div>
  );
}
