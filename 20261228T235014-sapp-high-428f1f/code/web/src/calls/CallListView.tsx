import { useId } from 'react';
import { useTranslation } from 'react-i18next';
import type { CallResponse } from '../api/schema';
import { formatTime, HOUR, MINUTE } from '../time/time';

interface CallListViewProps {
  title: string;
  calls: CallResponse[];
  chosenId: string | undefined;
  onChoose: (callId: string) => void;
}

const entryClass =
  'grid w-full cursor-pointer gap-0.5 rounded-chart border border-paper-edge border-l-4 border-l-water-deep bg-paper-raised px-3 py-2 text-left transition-colors hover:bg-water-shallow aria-pressed:border-l-ship-preview aria-pressed:bg-water-shallow';

export function CallListView({ title, calls, chosenId, onChoose }: CallListViewProps) {
  const { t } = useTranslation();
  const titleId = useId();
  return (
    <div className="grid content-start gap-2">
      <h2 id={titleId} className="font-chart text-lead font-semibold">
        {title}
      </h2>
      <ul aria-labelledby={titleId} className="grid gap-2">
        {calls.length === 0 ? <li className="border border-dashed border-ink-soft px-3 py-2 text-ink-soft">{t('calls.empty')}</li> : null}
        {calls.map((call) => (
          <li key={call.id}>
            <button
              type="button"
              aria-pressed={call.id === chosenId}
              onClick={() => {
                onChoose(call.id);
              }}
              className={entryClass}
            >
              <span className="flex flex-wrap justify-between gap-x-3">
                <span className="font-semibold wrap-anywhere">{call.vesselName}</span> <span>{t('calls.priority', { priority: call.priority })}</span>
              </span>{' '}
              <span className="text-note">
                {t('calls.requested', {
                  time: formatTime(Date.parse(call.requestedArrival)),
                  hours: Number(((call.stayMinutes * MINUTE) / HOUR).toFixed(1)),
                })}
              </span>{' '}
              <span className="text-note">
                {t(call.needsShorePower ? 'calls.shipWithPower' : 'calls.ship', { length: call.length, draught: call.draught })}
              </span>
            </button>
          </li>
        ))}
      </ul>
    </div>
  );
}
