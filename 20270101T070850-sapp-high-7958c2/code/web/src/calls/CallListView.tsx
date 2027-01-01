import { useId } from 'react';
import { useTranslation } from 'react-i18next';
import type { CallResponse } from '../api/schema';
import { Button } from '../shared/Button';
import { formatMoment } from '../shared/time';

interface CallListViewProps {
  title: string;
  calls: readonly CallResponse[];
  selectedId: string | undefined;
  onChoose: (callId: string) => void;
}

export function CallListView({ title, calls, selectedId, onChoose }: CallListViewProps) {
  const { t } = useTranslation();
  const titleId = useId();
  return (
    <div>
      <h2 id={titleId} className="font-chart text-lead">
        {title}
      </h2>
      <ul aria-labelledby={titleId} className="mt-2 grid gap-2">
        {calls.length === 0 ? <li className="text-ink-soft">{t('calls.empty')}</li> : null}
        {calls.map((call) => (
          <li key={call.id}>
            <Button
              tone="quiet"
              aria-current={call.id === selectedId ? 'true' : undefined}
              className="grid w-full grid-cols-[1fr_auto] gap-x-3 py-2 text-left aria-[current]:border-ship aria-[current]:bg-water-shallow aria-[current]:outline-2 aria-[current]:outline-ship"
              onClick={() => {
                onChoose(call.id);
              }}
            >
              <span className="min-w-0 [overflow-wrap:anywhere]">{call.vesselName}</span>
              <span>{t('calls.priority', { priority: call.priority })}</span>
              <span className="col-span-2 text-note font-normal">{t('calls.asksFor', { arrival: formatMoment(Date.parse(call.requestedArrival)) })}</span>
              <span className="col-span-2 text-note font-normal">{t('calls.size', { length: call.length, draught: call.draught })}</span>
            </Button>
          </li>
        ))}
      </ul>
    </div>
  );
}
