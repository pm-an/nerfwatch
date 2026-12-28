import { useId } from 'react';
import { useTranslation } from 'react-i18next';
import type { CallResponse } from '../api/schema';
import { formatStamp } from '../harbour/time';

interface CallListViewProps {
  title: string;
  calls: readonly CallResponse[];
  chosenId: string | undefined;
  onChoose: (id: string) => void;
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
        {calls.length === 0 ? <li className="text-ink-soft italic">{t('calls.empty')}</li> : null}
        {calls.map((call) => (
          <li key={call.id}>
            <button
              type="button"
              aria-current={call.id === chosenId ? 'true' : undefined}
              onClick={() => {
                onChoose(call.id);
              }}
              className="grid min-h-11 w-full cursor-pointer gap-1 rounded-chart border border-paper-edge bg-paper-raised px-3 py-2 text-left hover:border-water-deep aria-current:border-ink aria-current:bg-water-shallow"
            >
              <span className="flex flex-wrap items-baseline justify-between gap-x-3">
                <span className="min-w-0 font-chart text-lead wrap-anywhere">{call.vesselName}</span>
                <span className="text-note font-medium">{t('calls.priority', { priority: call.priority })}</span>
              </span>
              <span className="text-note text-ink-soft">{t('calls.wanted', { time: formatStamp(t, call.requestedArrival) })}</span>
            </button>
          </li>
        ))}
      </ul>
    </section>
  );
}
