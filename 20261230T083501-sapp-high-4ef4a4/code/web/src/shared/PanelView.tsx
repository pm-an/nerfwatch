import { type ReactNode, useId } from 'react';

/** A titled region beside the chart. */
export function PanelView({ title, children }: { title: string; children: ReactNode }) {
  const titleId = useId();
  return (
    <section aria-labelledby={titleId} className="grid gap-4 border border-ink bg-paper-raised p-4">
      <h2 id={titleId} className="font-chart text-lead wrap-anywhere">
        {title}
      </h2>
      {children}
    </section>
  );
}
