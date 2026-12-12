import { HttpErrorResponse } from '@angular/common/http';

/** Turns any API failure into one sentence a person can act on. */
export function errorMessage(error: unknown): string {
  if (!(error instanceof HttpErrorResponse)) return 'Something went wrong. Try again.';
  if (error.status === 0 || error.status === 502 || error.status === 504)
    return 'Cannot reach the bank right now. Check your connection and try again.';
  if (error.status === 429) return 'Too many attempts. Wait a minute, then try again.';

  // The API sends a list; ASP.NET model binding sends an object of lists.
  const errors: unknown = error.error?.errors;
  const messages = Array.isArray(errors) ? errors : errors && typeof errors === 'object' ? Object.values(errors).flat() : [];
  return messages.length > 0 ? messages.join(' ') : 'Something went wrong. Try again.';
}
