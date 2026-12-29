import { useEffect, useState } from 'react';
import { MINUTE } from '../time';
import { chartModel, type ChartInput } from './model';

export function useChartBehavior(input: Omit<ChartInput, 'now'>) {
  const [now, setNow] = useState(() => Date.now());
  useEffect(() => {
    const timer = setInterval(() => {
      setNow(Date.now());
    }, MINUTE);
    return () => {
      clearInterval(timer);
    };
  }, []);
  return chartModel({ ...input, now });
}
