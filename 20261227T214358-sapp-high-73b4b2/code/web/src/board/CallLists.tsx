import { useTranslation } from 'react-i18next';
import type { Call } from '../api/harbour';
import { CallListView } from './CallListView';

interface CallListsProps {
  calls: readonly Call[];
  selectedId: string | undefined;
  onSelect: (callId: string) => void;
}

export function CallLists({ calls, selectedId, onSelect }: CallListsProps) {
  const { t } = useTranslation();
  const shared = { selectedId, onSelect };
  return (
    <>
      <CallListView title={t('calls.waiting')} calls={calls.filter((call) => call.status === 'Waiting')} {...shared} />
      <CallListView title={t('calls.replan')} calls={calls.filter((call) => call.status === 'NeedsReplan')} problem {...shared} />
    </>
  );
}
