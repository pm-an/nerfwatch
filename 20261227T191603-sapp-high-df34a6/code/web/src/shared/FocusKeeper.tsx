import { useLayoutEffect, useRef, type ReactNode } from 'react';

interface FocusKeeperProps {
  /** Where the focus goes. The title also serves when the opener has left the page. */
  returnsTo: 'opener' | 'title';
  children: ReactNode;
}

function activeControl(): HTMLElement | null {
  const active = document.activeElement;
  return active instanceof HTMLElement && active !== document.body ? active : null;
}

/** Hands the focus back when a part of the page that holds it goes away, so a keyboard user keeps their place. */
export function FocusKeeper({ returnsTo, children }: FocusKeeperProps) {
  const part = useRef<HTMLDivElement>(null);
  useLayoutEffect(() => {
    const kept = part.current;
    const opener = returnsTo === 'opener' ? activeControl() : null;
    return () => {
      if (kept?.contains(document.activeElement)) {
        const target = opener?.isConnected ? opener : document.querySelector<HTMLElement>('h1');
        target?.focus();
      }
    };
  }, [returnsTo]);
  return <div ref={part}>{children}</div>;
}
