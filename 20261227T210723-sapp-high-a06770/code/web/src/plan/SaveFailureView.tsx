import { useTranslation } from 'react-i18next';
import { Notice } from '../shared/Notice';
import type { SaveFailure } from './usePlanBehavior';

export function SaveFailureView({ failure }: { failure: SaveFailure }) {
  const { t } = useTranslation();
  if (failure.kind !== 'violations') {
    return <Notice tone="problem">{t(`plan.${failure.kind}`)}</Notice>;
  }
  return (
    <Notice tone="problem">
      <ul>
        {failure.codes.map((code) => (
          <li key={code}>{t(`violations.${code}`)}</li>
        ))}
      </ul>
    </Notice>
  );
}
