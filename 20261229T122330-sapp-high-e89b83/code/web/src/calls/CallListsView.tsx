import { useTranslation } from 'react-i18next';
import type { CallResponse } from '../api/schema';
import { formatMoment } from '../time/time';

interface CallListsViewProps {
  calls: CallResponse[];
  chosenId: string | undefined;
  onChoose: (callId: string) => void;
}

export function CallListsView({ calls, ...choice }: CallListsViewProps) {
  const { t } = useTranslation();
  return (
    <>
      <CallListView title={t('calls.replan')} calls={calls.filter((call) => call.status === 'NeedsReplan')} {...choice} />
      <CallListView title={t('calls.waiting')} calls={calls.filter((call) => call.status === 'Waiting')} {...choice} />
    </>
  );
}

function CallListView({ title, calls, chosenId, onChoose }: CallListsViewProps & { title: string }) {
  const { t } = useTranslation();
  return (
    <div>
      <h2 className="font-chart text-lead">{title}</h2>
      <ul aria-label={title} className="mt-2 grid gap-2">
        {calls.length === 0 ? <li className="text-ink-soft">{t('calls.empty')}</li> : null}
        {calls.map((call) => (
          <li key={call.id}>
            <CallEntryView call={call} isChosen={call.id === chosenId} onChoose={onChoose} />
          </li>
        ))}
      </ul>
    </div>
  );
}

function CallEntryView({ call, isChosen, onChoose }: { call: CallResponse; isChosen: boolean; onChoose: (callId: string) => void }) {
  const { t } = useTranslation();
  const edge = call.status === 'NeedsReplan' ? 'border-l-problem' : 'border-l-water-deep';
  return (
    <button
      type="button"
      aria-current={isChosen ? 'true' : undefined}
      onClick={() => {
        onChoose(call.id);
      }}
      className={`grid w-full cursor-pointer gap-0.5 rounded-chart border border-l-4 border-paper-edge ${edge} bg-paper-raised px-3 py-2 text-left wrap-anywhere transition-colors hover:bg-water-shallow aria-[current=true]:bg-water-shallow`}
    >
      <span className="flex flex-wrap justify-between gap-x-3">
        <span className="font-chart text-lead">{call.vesselName}</span>{' '}
        <span className="font-medium">{t('calls.priority', { priority: call.priority })}</span>
      </span>{' '}
      <span>{t('calls.requested', { arrival: formatMoment(Date.parse(call.requestedArrival)) })}</span>{' '}
      <span className="text-note text-ink-soft">{t('calls.size', { length: call.length, draught: call.draught })}</span>
      {call.status === 'NeedsReplan' && call.plannedBerth !== null && call.plannedArrival !== null ? (
        <span className="text-note text-problem">{t('calls.lost', { berth: call.plannedBerth, arrival: formatMoment(Date.parse(call.plannedArrival)) })}</span>
      ) : null}
    </button>
  );
}
