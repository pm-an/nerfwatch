import { useId, type ReactNode, type Ref } from 'react';

interface PanelProps {
  title: string;
  titleRef?: Ref<HTMLHeadingElement>;
  children: ReactNode;
}

/** A titled region that takes the focus when it opens. */
export function PanelView({ title, titleRef, children }: PanelProps) {
  const titleId = useId();
  return (
    <section aria-labelledby={titleId} className="panel-in grid gap-4 border border-paper-edge bg-paper-raised p-4 sm:p-5">
      <h2 id={titleId} ref={titleRef} tabIndex={-1} className="font-chart text-lead wrap-anywhere">
        {title}
      </h2>
      {children}
    </section>
  );
}
