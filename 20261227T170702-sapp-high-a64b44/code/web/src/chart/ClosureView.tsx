import type { ClosureBar } from './chartModel';

export function ClosureView({ closure }: { closure: ClosureBar }) {
  return (
    <p
      className={`col-start-1 row-start-1 min-w-0 self-start bg-paper-raised px-1 py-0.5 text-note leading-tight font-medium wrap-anywhere text-problem ${closure.endsWithView ? 'text-right' : ''}`}
      style={{ marginLeft: `${closure.box.left}%`, width: `${closure.box.width}%` }}
    >
      {closure.reason}
    </p>
  );
}
