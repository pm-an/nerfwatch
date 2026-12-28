import type { ComponentProps } from 'react';

type ButtonProps = ComponentProps<'button'> & { tone?: 'main' | 'quiet' };

const tones = {
  main: 'bg-ink text-paper-raised hover:bg-water-deep',
  quiet: 'border border-ink-soft bg-paper-raised text-ink hover:bg-water-shallow',
};

export function Button({ tone = 'main', type = 'button', className = '', ...rest }: ButtonProps) {
  return (
    <button
      type={type}
      className={`min-h-11 cursor-pointer rounded-chart px-4 font-medium transition-colors disabled:cursor-default disabled:opacity-60 ${tones[tone]} ${className}`}
      {...rest}
    />
  );
}
