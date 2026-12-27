import { type ReactNode, useId } from 'react';
import { focusWhenShown } from './focus';

interface PanelViewProps {
  title: string;
  children: ReactNode;
}

/** A named region that opens beside the chart. */
export function PanelView({ title, children }: PanelViewProps) {
  const id = useId();
  return (
    <section aria-labelledby={id} className="surfacing grid gap-4 border-2 border-ink bg-paper-raised p-4">
      <h2 id={id} ref={focusWhenShown} tabIndex={-1} className="font-chart text-lead font-bold wrap-anywhere">
        {title}
      </h2>
      {children}
    </section>
  );
}
