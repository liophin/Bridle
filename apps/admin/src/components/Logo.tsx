import { cn } from '@/lib/cn';

export function Logo({ className, inverted = false }: { className?: string; inverted?: boolean }) {
  return (
    <span className={cn('inline-flex items-center gap-2.5', className)}>
      <svg viewBox="0 0 32 32" className="size-8" aria-hidden>
        <rect width="32" height="32" rx="7" className={inverted ? 'fill-paper' : 'fill-ink'} />
        <path
          d="M9 8h8.5a5 5 0 0 1 0 10H9zm0 10h9.5a5 5 0 0 1 0 10H9z"
          fill="none"
          className="stroke-accent"
          strokeWidth="2.6"
          strokeLinejoin="round"
        />
      </svg>
      <span
        className={cn(
          'text-[17px] font-semibold tracking-tight',
          inverted ? 'text-paper' : 'text-ink',
        )}
      >
        Bridle
      </span>
    </span>
  );
}
