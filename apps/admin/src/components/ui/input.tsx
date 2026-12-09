import type { InputHTMLAttributes, TextareaHTMLAttributes } from 'react';
import { cn } from '@/lib/cn';

const control =
  'w-full rounded-control border border-line-strong bg-surface px-3.5 text-[15px] text-ink placeholder:text-ink-faint transition-colors hover:border-ink-faint focus:border-ink focus:outline-none aria-[invalid=true]:border-danger';

export function Input({ className, ...props }: InputHTMLAttributes<HTMLInputElement>) {
  return <input className={cn(control, 'h-11', className)} {...props} />;
}

export function Textarea({ className, ...props }: TextareaHTMLAttributes<HTMLTextAreaElement>) {
  return (
    <textarea
      className={cn(control, 'min-h-40 resize-y py-3 leading-relaxed', className)}
      {...props}
    />
  );
}
