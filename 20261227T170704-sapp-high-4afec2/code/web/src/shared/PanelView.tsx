import { useId, type ReactNode, type RefObject } from 'react';

interface PanelViewProps {
  title: string;
  heading: RefObject<HTMLHeadingElement | null>;
  children: ReactNode;
}

/** A sheet laid over the chart table: a region with its title as name. */
export function PanelView({ title, heading, children }: PanelViewProps) {
  const id = useId();
  return (
    <section aria-labelledby={id} className="sheet grid grid-cols-1 gap-4 border border-ink bg-paper-raised p-4">
      <h2 id={id} ref={heading} tabIndex={-1} className="font-chart text-lead wrap-anywhere">{title}</h2>
      {children}
    </section>
  );
}
