import { DestroyRef, Signal, inject, signal } from '@angular/core';
import { Observable, Subscription } from 'rxjs';
import { errorMessage } from './error-message';

export interface Loadable<T> {
  readonly data: Signal<T | null>;
  readonly error: Signal<string | null>;
  readonly loading: Signal<boolean>;
  /** Fetches again, keeping the current data on screen until the new data arrives. */
  reload(): void;
  set(value: T): void;
}

/** Tracks one request's data, loading, and error state. Call from an injection context. */
export function loadable<T>(fetch: () => Observable<T>, { immediate = true } = {}): Loadable<T> {
  const data = signal<T | null>(null);
  const error = signal<string | null>(null);
  const loading = signal(false);
  let current: Subscription | undefined;

  const reload = () => {
    current?.unsubscribe();
    loading.set(true);
    error.set(null);
    current = fetch().subscribe({
      next: (value) => {
        data.set(value);
        loading.set(false);
      },
      error: (e: unknown) => {
        error.set(errorMessage(e));
        loading.set(false);
      },
    });
  };

  inject(DestroyRef).onDestroy(() => current?.unsubscribe());
  if (immediate) reload();
  return { data, error, loading, reload, set: (value) => data.set(value) };
}
