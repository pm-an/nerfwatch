import { useTranslation } from 'react-i18next';
import { Notice } from '../shared/Notice';
import type { SaveFailure } from './usePlanBehavior';

export function SaveFailureView({ failure }: { failure: SaveFailure }) {
  const { t } = useTranslation();
  if (failure.kind !== 'broken') {
    return <Notice tone="problem">{t(failure.kind === 'conflict' ? 'plan.conflict' : 'plan.failed')}</Notice>;
  }
  return (
    <Notice tone="problem">
      <p className="font-medium">{t('plan.broken')}</p>
      <ul className="list-disc pl-5">
        {failure.violations.map((code) => (
          <li key={code}>{t(`violations.${code}`)}</li>
        ))}
      </ul>
    </Notice>
  );
}
