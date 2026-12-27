import type { ReactNode } from 'react';

interface ChartHeadingViewProps {
  title: string;
  children?: ReactNode;
}

/** A line of text of its own in the chart, which stays in sight while the chart scrolls sideways. */
export function ChartHeadingView({ title, children }: ChartHeadingViewProps) {
  return (
    <div className="sticky left-0 flex w-fit max-w-72 flex-wrap items-baseline gap-x-3 px-2 pt-2 sm:max-w-xl">
      <h2 className="font-chart text-lead">{title}</h2>
      {children}
    </div>
  );
}
