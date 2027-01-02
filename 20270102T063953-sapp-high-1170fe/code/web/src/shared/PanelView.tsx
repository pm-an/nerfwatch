import { useId, type ReactNode } from 'react';

// Runs once, when the heading appears: the planner just asked for this panel, so the keyboard goes there too.
const focusHeading = (heading: HTMLHeadingElement | null) => {
  heading?.focus();
};

export function PanelView({ title, children }: { title: string; children: ReactNode }) {
  const titleId = useId();
  return (
    <section aria-labelledby={titleId} className="grid gap-4 border-2 border-ink bg-paper-raised p-4">
      <h2 id={titleId} ref={focusHeading} tabIndex={-1} className="w-fit font-chart text-lead font-bold wrap-anywhere">
        {title}
      </h2>
      {children}
    </section>
  );
}
