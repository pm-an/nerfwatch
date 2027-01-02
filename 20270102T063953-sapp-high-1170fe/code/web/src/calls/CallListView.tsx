import { useId } from 'react';
import { useTranslation } from 'react-i18next';
import type { CallResponse } from '../api/schema';
import { formatMoment } from '../shared/time';

interface CallListViewProps {
  title: string;
  calls: CallResponse[];
  chosenId: string | undefined;
  onChoose: (callId: string) => void;
}

function CallView({ call, isChosen, onChoose }: { call: CallResponse; isChosen: boolean; onChoose: (callId: string) => void }) {
  const { t } = useTranslation();
  return (
    <button
      type="button"
      aria-current={isChosen}
      onClick={() => {
        onChoose(call.id);
      }}
      className="w-full cursor-pointer border-l-4 border-transparent px-3 py-2 text-left transition-colors hover:bg-water-shallow aria-current:border-ship-preview aria-current:bg-paper-raised"
    >
      <span className="flex flex-wrap items-baseline justify-between gap-x-3">
        <span className="font-chart text-lead font-bold wrap-anywhere">{call.vesselName}</span>{' '}
        <span className="text-note">{t('calls.priority', { priority: call.priority })}</span>
      </span>{' '}
      <span className="block text-note text-ink-soft">
        {t('calls.details', { requested: formatMoment(Date.parse(call.requestedArrival)), stay: call.stayMinutes / 60, draught: call.draught })}
      </span>
    </button>
  );
}

export function CallListView({ title, calls, chosenId, onChoose }: CallListViewProps) {
  const { t } = useTranslation();
  const titleId = useId();
  return (
    <section>
      <h2 id={titleId} className="border-b border-ink pb-1 font-chart text-lead font-bold">
        {title}
      </h2>
      <ul aria-labelledby={titleId} className="divide-y divide-paper-edge">
        {calls.length === 0 ? <li className="px-3 py-2 text-ink-soft">{t('calls.empty')}</li> : null}
        {calls.map((call) => (
          <li key={call.id}>
            <CallView call={call} isChosen={call.id === chosenId} onChoose={onChoose} />
          </li>
        ))}
      </ul>
    </section>
  );
}
