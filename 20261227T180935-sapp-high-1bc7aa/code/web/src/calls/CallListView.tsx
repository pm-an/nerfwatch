import { useId } from 'react';
import { useTranslation } from 'react-i18next';
import type { CallResponse } from '../api/schema';
import { Button } from '../shared/Button';
import { formatMoment } from '../shared/time';
import { hoursAndMinutes } from './stayLength';

interface CallListViewProps {
  title: string;
  calls: CallResponse[];
  chosenCall: string | undefined;
  onChoose: (callId: string) => void;
}

export function CallListView({ title, calls, chosenCall, onChoose }: CallListViewProps) {
  const { t } = useTranslation();
  const headingId = useId();
  return (
    <section className="grid gap-2">
      <h2 id={headingId} className="font-chart text-lead">
        {title}
      </h2>
      <ul aria-labelledby={headingId} className="grid gap-2">
        {calls.length === 0 ? <li className="border border-dashed border-ink-soft px-4 py-3 text-ink-soft">{t('calls.empty')}</li> : null}
        {calls.map((call) => (
          <li key={call.id}>
            <Button
              tone="quiet"
              id={`call-${call.id}`}
              aria-current={call.id === chosenCall}
              className="grid w-full gap-0.5 py-2 text-left aria-current:border-l-8 aria-current:bg-water-shallow"
              onClick={() => {
                onChoose(call.id);
              }}
            >
              <span className="flex flex-wrap items-baseline justify-between gap-x-3">
                <span className="wrap-anywhere">{call.vesselName}</span>
                <span className="text-note whitespace-nowrap">{t('calls.priority', { priority: call.priority })}</span>
              </span>
              <span className="text-note font-normal">
                {t('calls.requested', { arrival: formatMoment(call.requestedArrival), ...hoursAndMinutes(call.stayMinutes) })}
              </span>
            </Button>
          </li>
        ))}
      </ul>
    </section>
  );
}
