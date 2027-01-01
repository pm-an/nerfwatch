import { useTranslation } from 'react-i18next';
import { Notice } from '../shared/Notice';
import type { PlanProblem } from './usePlanBehavior';

export function PlanProblemView({ problem }: { problem: PlanProblem }) {
  const { t } = useTranslation();
  return (
    <Notice tone="problem">
      {problem.kind === 'broken' ? (
        <>
          <p className="font-medium">{t('plan.broken')}</p>
          <ul className="list-disc pl-5">
            {problem.violations.map((code) => (
              <li key={code}>{t(`violations.${code}`)}</li>
            ))}
          </ul>
        </>
      ) : (
        t(problem.kind === 'conflict' ? 'plan.conflict' : 'plan.failed')
      )}
    </Notice>
  );
}
