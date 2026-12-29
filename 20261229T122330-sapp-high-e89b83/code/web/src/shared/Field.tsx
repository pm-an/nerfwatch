import { useId, type ReactNode } from 'react';

interface FieldProps {
  label: string;
  error?: string | undefined;
  children: (control: { id: string; className: string; 'aria-describedby'?: string; 'aria-invalid'?: true }) => ReactNode;
}

const controlClass = 'min-h-11 w-full rounded-chart border border-ink-soft bg-paper-raised px-3 text-ink aria-invalid:border-problem';

export function Field({ label, error, children }: FieldProps) {
  const id = useId();
  const errorId = `${id}-error`;
  return (
    <div className="grid gap-1">
      <label htmlFor={id} className="font-medium">
        {label}
      </label>
      {children({ id, className: controlClass, ...(error ? { 'aria-describedby': errorId, 'aria-invalid': true as const } : {}) })}
      {error ? (
        <p id={errorId} className="text-note text-problem">
          {error}
        </p>
      ) : null}
    </div>
  );
}
