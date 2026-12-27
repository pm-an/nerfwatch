import { useId } from 'react';
import { useTranslation } from 'react-i18next';
import type { Call } from '../api/client';
import { formatMoment } from '../time';
import { CallFactsView } from './CallFactsView';

interface CallListProps {
  title: string;
  calls: readonly Call[];
  selectedId: string | undefined;
  onChoose: (id: string) => void;
}

export function CallListView({ title, calls, selectedId, onChoose }: CallListProps) {
  const { t } = useTranslation();
  const headingId = useId();
  return (
    <div className="grid gap-2">
      <h2 id={headingId} className="border-b border-ink-soft font-chart text-lead">
        {title}
      </h2>
      <ul aria-labelledby={headingId} className="grid grid-cols-1 gap-2">
        {calls.length === 0 ? <li className="text-ink-soft">{t('calls.empty')}</li> : null}
        {calls.map((call) => (
          <li key={call.id}>
            <button
              type="button"
              aria-current={call.id === selectedId ? 'true' : undefined}
              className="grid w-full cursor-pointer gap-1 rounded-chart border border-paper-edge bg-paper-raised p-3 text-left transition-colors [overflow-wrap:anywhere] hover:bg-water-shallow aria-[current=true]:border-ship-preview aria-[current=true]:ring-2 aria-[current=true]:ring-ship-preview"
              onClick={() => {
                onChoose(call.id);
              }}
            >
              <span className="flex flex-wrap items-baseline justify-between gap-x-3">
                <span className="font-chart text-lead">{call.vesselName}</span>
                <span className="text-note font-medium">{t('calls.priority', { priority: call.priority })}</span>
              </span>
              <CallFactsView call={call} />
              {call.status === 'NeedsReplan' && call.plannedArrival ? (
                <span className="text-note text-problem">
                  {t('calls.was', { berth: call.plannedBerth, arrival: formatMoment(call.plannedArrival) })}
                </span>
              ) : null}
            </button>
          </li>
        ))}
      </ul>
    </div>
  );
}
