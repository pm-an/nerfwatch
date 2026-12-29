import { useTranslation } from 'react-i18next';
import { Button } from '../shared/Button';

export function MissingCallView({ onClose }: { onClose: () => void }) {
  const { t } = useTranslation();
  return (
    <div className="grid justify-items-start gap-2 rounded-chart border border-ink bg-paper-raised p-4">
      <p>{t('plan.gone')}</p>
      <Button tone="quiet" onClick={onClose}>
        {t('plan.close')}
      </Button>
    </div>
  );
}
