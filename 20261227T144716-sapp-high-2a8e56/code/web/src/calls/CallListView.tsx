import { useId } from 'react';
import { useTranslation } from 'react-i18next';
import type { CallResponse } from '../api/schema';
import { formatTime } from '../shared/time';

interface CallListViewProps {
  title: string;
  calls: CallResponse[];
  selectedId: string | undefined;
  onChoose: (callId: string) => void;
}

export function CallListView({ title, calls, selectedId, onChoose }: CallListViewProps) {
  const { t } = useTranslation();
  const titleId = useId();
  return (
    <div className="grid content-start gap-2">
      <h2 id={titleId} className="font-chart text-lead">
        {title}
      </h2>
      <ul aria-labelledby={titleId} className="grid border-t border-ink">
        {calls.length === 0 ? <li className="py-3 text-ink-soft">{t('calls.empty')}</li> : null}
        {calls.map((call) => (
          <li key={call.id} className="border-b border-paper-edge">
            <button
              type="button"
              aria-pressed={call.id === selectedId}
              onClick={() => {
                onChoose(call.id);
              }}
              className="grid w-full cursor-pointer gap-1 border-l-4 border-transparent px-3 py-2 text-left transition-colors hover:bg-water-shallow aria-pressed:border-ship aria-pressed:bg-water-shallow"
            >
              <span className="font-medium wrap-anywhere">{call.vesselName}</span>
              <span className="flex flex-wrap justify-between gap-x-3 text-note">
                <span>{t('calls.requested', { arrival: formatTime(Date.parse(call.requestedArrival)) })}</span>
                <span>{t('calls.priority', { priority: call.priority })}</span>
              </span>
            </button>
          </li>
        ))}
      </ul>
    </div>
  );
}
