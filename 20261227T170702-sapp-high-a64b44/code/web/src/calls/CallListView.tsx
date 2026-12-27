import { useId } from 'react';
import { useTranslation } from 'react-i18next';
import type { CallResponse } from '../api/schema';
import { formatTime } from '../shared/time';
import { formatStay } from './formatStay';

interface CallListViewProps {
  title: string;
  calls: CallResponse[];
  chosenCallId: string | undefined;
  onChoose: (callId: string) => void;
}

export function CallListView({ title, calls, chosenCallId, onChoose }: CallListViewProps) {
  const { t } = useTranslation();
  const id = useId();
  return (
    <div className="grid gap-2">
      <h2 id={id} className="border-b border-ink font-chart text-lead font-bold">
        {title}
      </h2>
      <ul aria-labelledby={id} className="grid gap-1">
        {calls.length === 0 ? <li>{t('calls.empty')}</li> : null}
        {calls.map((call) => (
          <li key={call.id}>
            <CallButton call={call} isChosen={call.id === chosenCallId} onChoose={onChoose} />
          </li>
        ))}
      </ul>
    </div>
  );
}

interface CallButtonProps {
  call: CallResponse;
  isChosen: boolean;
  onChoose: (callId: string) => void;
}

function CallButton({ call, isChosen, onChoose }: CallButtonProps) {
  const { t } = useTranslation();
  const arrival = formatTime(Date.parse(call.requestedArrival));
  return (
    <button
      type="button"
      aria-pressed={isChosen}
      onClick={() => {
        onChoose(call.id);
      }}
      className={`grid min-h-11 w-full cursor-pointer gap-0.5 rounded-chart border px-3 py-2 text-left transition-colors hover:bg-water-shallow ${isChosen ? 'border-ink bg-water-shallow' : 'border-paper-edge bg-paper-raised'}`}
    >
      <span className="flex flex-wrap justify-between gap-x-3">
        <span className="min-w-0 font-medium wrap-anywhere">{call.vesselName}</span>{' '}
        <span className="text-note">{t('calls.priority', { priority: call.priority })}</span>
      </span>{' '}
      <span className="text-note">{t('calls.asks', { arrival, stay: formatStay(t, call.stayMinutes) })}</span>
    </button>
  );
}
