import { useId } from 'react';
import { useTranslation } from 'react-i18next';
import type { CallResponse } from '../api/schema';
import { formatMoment } from '../time/time';

interface CallListViewProps {
  title: string;
  calls: readonly CallResponse[];
  chosenId: string | undefined;
  tone: 'calm' | 'problem';
  onChoose: (callId: string) => void;
}

const marks = { calm: 'border-l-water-deep', problem: 'border-l-problem' };

export function CallListView({ title, calls, chosenId, tone, onChoose }: CallListViewProps) {
  const { t } = useTranslation();
  const titleId = useId();
  return (
    <section className="grid grid-cols-1 gap-2">
      <h2 id={titleId} className="font-chart text-lead">{title}</h2>
      <ul aria-labelledby={titleId} className="grid grid-cols-1 gap-2">
        {calls.length === 0 ? <li className="border border-dashed border-ink-soft px-3 py-3 text-ink-soft">{t('calls.empty')}</li> : null}
        {calls.map((call) => (
          <li key={call.id}>
            <button
              type="button"
              aria-current={call.id === chosenId ? 'true' : undefined}
              onClick={() => { onChoose(call.id); }}
              className={`grid w-full cursor-pointer grid-cols-1 gap-1 rounded-chart border border-l-4 border-ink-soft ${marks[tone]} bg-paper-raised px-3 py-2 text-left transition-colors hover:bg-water-shallow aria-current:border-ink aria-current:bg-water-shallow`}
            >
              <span className="flex flex-wrap items-baseline justify-between gap-x-3">
                <span className="min-w-0 font-semibold wrap-anywhere">{call.vesselName}</span>
                <span className="text-note">{t('calls.priority', { priority: call.priority })}</span>
              </span>
              <span className="flex flex-wrap justify-between gap-x-3 text-note text-ink-soft">
                <span>{t('calls.requested', { time: formatMoment(Date.parse(call.requestedArrival)) })}</span>
                <span className="min-w-0 wrap-anywhere">{t('calls.size', { length: call.length, draught: call.draught })}</span>
              </span>
            </button>
          </li>
        ))}
      </ul>
    </section>
  );
}
