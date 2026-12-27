import { useTranslation } from 'react-i18next';
import { Notice } from '../shared/Notice';
import type { PlanProblem } from './usePlanBehavior';

export function PlanProblemView({ problem }: { problem: PlanProblem | null }) {
  const { t } = useTranslation();
  if (problem === null) {
    return null;
  }
  if (problem.kind !== 'violations') {
    return <Notice tone="problem">{t(problem.kind === 'conflict' ? 'plan.conflict' : 'plan.failed')}</Notice>;
  }
  return (
    <Notice tone="problem">
      <p className="font-medium">{t('plan.broken')}</p>
      <ul className="list-disc pl-5">
        {problem.codes.map((code) => (
          <li key={code}>{t(`violations.${code}`)}</li>
        ))}
      </ul>
    </Notice>
  );
}
