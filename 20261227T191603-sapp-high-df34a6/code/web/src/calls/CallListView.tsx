import { useTranslation } from 'react-i18next';
import type { CallResponse } from '../api/schema';
import { Button } from '../shared/Button';
import { momentText } from '../shared/time';

interface CallListViewProps {
  title: string;
  calls: readonly CallResponse[];
  chosenId: string | undefined;
  onChoose: (call: CallResponse) => void;
}

function StayLength({ stayMinutes }: Pick<CallResponse, 'stayMinutes'>) {
  const { t } = useTranslation();
  const [hours, minutes] = [Math.floor(stayMinutes / 60), stayMinutes % 60];
  if (minutes === 0) {
    return t('calls.stayHours', { hours });
  }
  return hours === 0 ? t('calls.stayMinutes', { minutes }) : t('calls.stay', { hours, minutes });
}

function CallFacts({ call }: { call: CallResponse }) {
  const { t } = useTranslation();
  return (
    <>
      <span className="font-chart text-lead wrap-anywhere">{call.vesselName}</span>
      <span className="text-note">{t('calls.priority', { priority: call.priority })}</span>
      <span className="col-span-2 text-note font-normal">
        {t('calls.wants', { arrival: momentText(call.requestedArrival), draught: call.draught })}
      </span>
      <span className="col-span-2 text-note font-normal">
        <StayLength stayMinutes={call.stayMinutes} />
      </span>
      {call.plannedBerth !== null && call.plannedArrival !== null ? (
        <span className="col-span-2 text-note font-normal text-problem">
          {t('calls.was', { berth: call.plannedBerth, arrival: momentText(call.plannedArrival) })}
        </span>
      ) : null}
    </>
  );
}

export function CallListView({ title, calls, chosenId, onChoose }: CallListViewProps) {
  const { t } = useTranslation();
  return (
    <section className="grid content-start gap-2">
      <h2 className="font-chart text-lead">{title}</h2>
      <ul aria-label={title} className="grid gap-2">
        {calls.length === 0 ? <li className="border border-dashed border-ink-soft px-4 py-3 text-ink-soft">{t('calls.empty')}</li> : null}
        {calls.map((call) => (
          <li key={call.id}>
            <Button
              tone="quiet"
              className="grid w-full grid-cols-[minmax(0,1fr)_auto] items-baseline gap-x-3 py-2 text-left aria-[current=true]:border-l-8 aria-[current=true]:border-ship-preview"
              aria-current={call.id === chosenId}
              onClick={() => {
                onChoose(call);
              }}
            >
              <CallFacts call={call} />
            </Button>
          </li>
        ))}
      </ul>
    </section>
  );
}
