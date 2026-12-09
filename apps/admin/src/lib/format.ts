// The interface is English, so dates are too; the browser's own locale would mix languages on one line.
// Change it together with <html lang> when the app is translated.
const locale = globalThis.document?.documentElement.lang || 'en';
const dateTime = new Intl.DateTimeFormat(locale, { dateStyle: 'medium', timeStyle: 'short' });
const relative = new Intl.RelativeTimeFormat(locale, { numeric: 'auto' });

export function formatDateTime(value: string): string {
  return dateTime.format(new Date(value));
}

/** "3 minutes ago", "yesterday"; falls back to a date after a week. */
export function formatRelative(value: string, now: Date = new Date()): string {
  const seconds = Math.round((new Date(value).getTime() - now.getTime()) / 1000);
  const abs = Math.abs(seconds);
  if (abs < 60) return relative.format(seconds, 'second');
  if (abs < 3600) return relative.format(Math.round(seconds / 60), 'minute');
  if (abs < 86_400) return relative.format(Math.round(seconds / 3600), 'hour');
  if (abs < 604_800) return relative.format(Math.round(seconds / 86_400), 'day');
  return formatDateTime(value);
}
