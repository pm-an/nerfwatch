import type { ReactNode } from 'react';

interface NoticeProps {
  tone: 'problem' | 'progress';
  children: ReactNode;
}

export function Notice({ tone, children }: NoticeProps) {
  return tone === 'problem' ? (
    <div role="alert" className="border-l-4 border-problem bg-problem-soft px-4 py-3 text-ink">
      {children}
    </div>
  ) : (
    <div role="status" className="border-l-4 border-water-deep bg-water-shallow px-4 py-3 text-ink">
      {children}
    </div>
  );
}
