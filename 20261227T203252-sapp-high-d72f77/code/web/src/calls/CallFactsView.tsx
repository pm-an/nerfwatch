import { useTranslation } from 'react-i18next';
import type { Call } from '../api/client';
import { formatMoment } from '../time';

export function CallFactsView({ call }: { call: Call }) {
  const { t } = useTranslation();
  return (
    <span className="flex flex-wrap gap-x-3 text-note text-ink-soft">
      <span>{t('calls.requested', { time: formatMoment(call.requestedArrival) })}</span>
      <span>{t('calls.stay', { hours: Math.floor(call.stayMinutes / 60), minutes: call.stayMinutes % 60 })}</span>
      <span>{t('calls.size', { length: call.length, draught: call.draught })}</span>
      {call.needsShorePower ? <span>{t('calls.power')}</span> : null}
    </span>
  );
}
