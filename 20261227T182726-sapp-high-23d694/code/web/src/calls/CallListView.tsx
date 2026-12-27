import { useId } from 'react';
import { useTranslation } from 'react-i18next';
import type { CallResponse } from '../api/schema';
import { formatStay } from '../time/formatStay';
import { formatMoment } from '../time/time';

interface CallListViewProps {
  title: string;
  calls: readonly CallResponse[];
  chosenId: string | undefined;
  onChoose: (callId: string) => void;
}

export function CallListView({ title, calls, chosenId, onChoose }: CallListViewProps) {
  const { t } = useTranslation();
  const titleId = useId();
  return (
    <div>
      <h2 id={titleId} className="mb-2 border-b border-ink font-chart text-lead">
        {title}
      </h2>
      {calls.length === 0 ? <p className="text-ink-soft">{t('calls.empty')}</p> : null}
      <ul aria-labelledby={titleId} className="grid gap-2">
        {calls.map((call) => (
          <li key={call.id}>
            <CallEntryView call={call} isChosen={call.id === chosenId} onChoose={onChoose} />
          </li>
        ))}
      </ul>
    </div>
  );
}

interface CallEntryViewProps {
  call: CallResponse;
  isChosen: boolean;
  onChoose: (callId: string) => void;
}

function CallEntryView({ call, isChosen, onChoose }: CallEntryViewProps) {
  const { t } = useTranslation();
  const { vesselName, priority, length, draught, needsShorePower, requestedArrival, stayMinutes, plannedBerth, plannedArrival } = call;
  return (
    <button
      type="button"
      aria-current={isChosen}
      className={`grid w-full cursor-pointer gap-1 rounded-chart border px-3 py-2 text-left transition-colors hover:bg-water-shallow ${isChosen ? 'border-ink bg-water-shallow' : 'border-ink-soft bg-paper-raised'}`}
      onClick={() => {
        onChoose(call.id);
      }}
    >
      <span className="flex flex-wrap items-baseline justify-between gap-x-3">
        <span className="min-w-0 font-bold wrap-anywhere">{vesselName}</span>
        <span className="text-note">{t('calls.priority', { priority })}</span>
      </span>
      <span className="text-note">
        {t('calls.wish', { arrival: formatMoment(Date.parse(requestedArrival)), stay: formatStay(t, stayMinutes) })}
      </span>
      <span className="text-note">{t(needsShorePower ? 'calls.shipPower' : 'calls.ship', { length, draught })}</span>
      {plannedBerth !== null && plannedArrival !== null ? (
        <span className="text-note text-problem">{t('calls.lostPlan', { berth: plannedBerth, arrival: formatMoment(Date.parse(plannedArrival)) })}</span>
      ) : null}
    </button>
  );
}
