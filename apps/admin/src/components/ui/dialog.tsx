import * as RadixDialog from '@radix-ui/react-dialog';
import { X } from 'lucide-react';
import type { ReactNode } from 'react';
import { cn } from '@/lib/cn';

interface DialogProps {
  open: boolean;
  onOpenChange: (open: boolean) => void;
  title: string;
  description?: string;
  children: ReactNode;
  /** `sheet` fills the screen on phones and floats as a panel from 640px up. */
  size?: 'sheet' | 'compact';
}

export function Dialog({
  open,
  onOpenChange,
  title,
  description,
  children,
  size = 'sheet',
}: DialogProps) {
  return (
    <RadixDialog.Root open={open} onOpenChange={onOpenChange}>
      <RadixDialog.Portal>
        <RadixDialog.Overlay className="fixed inset-0 z-40 bg-ink/35 backdrop-blur-[2px]" />
        <RadixDialog.Content
          // Radix warns about a missing description unless it is opted out explicitly.
          {...(description ? {} : { 'aria-describedby': undefined })}
          className={cn(
            'fixed z-50 flex flex-col bg-surface text-ink focus:outline-none',
            size === 'sheet'
              ? 'inset-0 sm:inset-auto sm:top-[8vh] sm:left-1/2 sm:max-h-[84vh] sm:w-[min(640px,92vw)] sm:-translate-x-1/2 sm:rounded-panel sm:border sm:border-line'
              : 'top-1/2 left-1/2 w-[min(420px,92vw)] -translate-x-1/2 -translate-y-1/2 rounded-panel border border-line',
          )}
        >
          <header className="flex items-start justify-between gap-4 border-b border-line px-5 pt-[max(1rem,env(safe-area-inset-top))] pb-4 sm:px-6 sm:pt-5">
            <div className="min-w-0">
              <RadixDialog.Title className="text-lg font-semibold tracking-tight">
                {title}
              </RadixDialog.Title>
              {description ? (
                <RadixDialog.Description className="mt-1 text-sm text-ink-muted">
                  {description}
                </RadixDialog.Description>
              ) : null}
            </div>
            <RadixDialog.Close
              className="-mr-2 grid size-10 shrink-0 place-items-center rounded-control text-ink-muted hover:bg-sunken hover:text-ink"
              aria-label="Close"
            >
              <X className="size-5" />
            </RadixDialog.Close>
          </header>
          {children}
        </RadixDialog.Content>
      </RadixDialog.Portal>
    </RadixDialog.Root>
  );
}
