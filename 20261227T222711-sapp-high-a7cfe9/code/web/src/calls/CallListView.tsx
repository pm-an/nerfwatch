import { useId } from 'react';
import { useTranslation } from 'react-i18next';
import type { Call } from '../api/client';
import { formatMoment } from '../shared/time';

interface CallListViewProps {
  title: string;
  calls: readonly Call[];
  selectedId: string | undefined;
  onSelect: (callId: string) => void;
}

export function CallListView({ title, calls, selectedId, onSelect }: CallListViewProps) {
  const { t } = useTranslation();
  const titleId = useId();
  return (
    <div className="grid grid-cols-[minmax(0,1fr)] content-start gap-2">
      <h2 id={titleId} className="border-b-2 border-ink font-chart text-lead font-semibold">
        {title}
      </h2>
      <ul aria-labelledby={titleId} className="grid grid-cols-[minmax(0,1fr)] gap-1">
        {calls.length === 0 ? <li className="text-ink-soft italic">{t('calls.empty')}</li> : null}
        {calls.map((call) => (
          <li key={call.id}>
            <button
              type="button"
              aria-current={call.id === selectedId || undefined}
              className="grid min-h-11 w-full cursor-pointer grid-cols-[minmax(0,1fr)] gap-0.5 rounded-chart border border-paper-edge bg-paper-raised px-3 py-2 text-left hover:bg-water-shallow aria-current:border-ink aria-current:bg-water-shallow"
              onClick={() => {
                onSelect(call.id);
              }}
            >
              <span className="font-medium break-all">{call.vesselName}</span>{' '}
              <span className="flex flex-wrap justify-between gap-x-3 text-note text-ink-soft">
                <span>{t('calls.priority', { priority: call.priority })}</span> <span>{t('calls.requested', { time: formatMoment(call.requestedArrival) })}</span>
              </span>
            </button>
          </li>
        ))}
      </ul>
    </div>
  );
}
