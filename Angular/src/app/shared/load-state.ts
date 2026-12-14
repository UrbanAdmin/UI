import { HttpErrorResponse } from '@angular/common/http';
import { OperatorFunction, catchError, map, of, startWith, throwError, timeout } from 'rxjs';

// 034-ui-flow-polish US1 (data-model.md LoadState): what a list screen shows right now.
// - loading: first load running, nothing shown yet.
// - ready: data to show; `refreshing` while a reload runs over it, `refreshFailed` when that reload failed and the
//   earlier data is still shown (FR-006, the screen adds "No se pudo actualizar.").
// - error: the load failed with nothing to show; the screen offers "Reintentar".
// Empty is `ready` with an empty list, decided by the screen.
export type LoadState<T> =
  | { status: 'loading' }
  | { status: 'ready'; data: T; refreshing?: true; refreshFailed?: true }
  | { status: 'error' };

/** Requests give up after 60 s (research R8, A1), so a screen never spins forever. */
export const LOAD_TIMEOUT_MS = 60_000;

/**
 * Maps a one-shot request into LoadState. Pass the data already on screen as `previous` for a reload: it is kept
 * (refreshing, then refreshFailed on failure) instead of falling back to loading/error. An HTTP 401 is rethrown,
 * not mapped: the auth interceptor signs the user out (research R8).
 */
export function toLoadState<T>(previous?: T): OperatorFunction<T, LoadState<T>> {
  const hasPrevious = previous !== undefined;
  return (source) =>
    source.pipe(
      timeout(LOAD_TIMEOUT_MS),
      map((data): LoadState<T> => ({ status: 'ready', data })),
      catchError((err: unknown) => {
        if (err instanceof HttpErrorResponse && err.status === 401) {
          return throwError(() => err);
        }
        return of<LoadState<T>>(
          hasPrevious
            ? { status: 'ready', data: previous as T, refreshFailed: true }
            : { status: 'error' },
        );
      }),
      startWith<LoadState<T>>(
        hasPrevious
          ? { status: 'ready', data: previous as T, refreshing: true }
          : { status: 'loading' },
      ),
    );
}

/** The data of a ready state, else undefined: what a reload passes as `previous`. */
export function shownData<T>(state: LoadState<T>): T | undefined {
  return state.status === 'ready' ? state.data : undefined;
}
