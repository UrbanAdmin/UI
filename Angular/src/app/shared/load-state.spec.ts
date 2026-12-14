import { HttpErrorResponse } from '@angular/common/http';
import { NEVER, Observable, Subject, defer, of, throwError } from 'rxjs';

import { LoadState, toLoadState } from './load-state';

// 034-ui-flow-polish US1 (FR-005..FR-007, research R8): what a list screen shows while it loads, when it fails,
// and when a reload fails while data is already on screen.
describe('toLoadState', () => {
  function collect<T>(source: Observable<LoadState<T>>): {
    states: LoadState<T>[];
    error: unknown;
  } {
    const result: { states: LoadState<T>[]; error: unknown } = { states: [], error: undefined };
    source.subscribe({ next: (s) => result.states.push(s), error: (e) => (result.error = e) });
    return result;
  }

  afterEach(() => {
    vi.useRealTimers();
  });

  it('emits loading then ready with the data', () => {
    const { states } = collect(of([1, 2]).pipe(toLoadState<number[]>()));

    expect(states).toEqual([{ status: 'loading' }, { status: 'ready', data: [1, 2] }]);
  });

  it('emits loading then error when the request fails', () => {
    const { states, error } = collect(
      throwError(() => new HttpErrorResponse({ status: 0 })).pipe(toLoadState<number[]>()),
    );

    expect(states).toEqual([{ status: 'loading' }, { status: 'error' }]);
    expect(error).toBeUndefined();
  });

  it('emits loading again and refetches when re-subscribed after an error', () => {
    let calls = 0;
    const source = defer(() => {
      calls++;
      return calls === 1 ? throwError(() => new HttpErrorResponse({ status: 500 })) : of(['ok']);
    }).pipe(toLoadState<string[]>());

    const first = collect(source);
    const second = collect(source);

    expect(calls).toBe(2);
    expect(first.states.at(-1)).toEqual({ status: 'error' });
    expect(second.states).toEqual([{ status: 'loading' }, { status: 'ready', data: ['ok'] }]);
  });

  it('rethrows an HTTP 401 (the auth interceptor signs out) instead of showing the error state', () => {
    const unauthorized = new HttpErrorResponse({ status: 401 });
    const { states, error } = collect(throwError(() => unauthorized).pipe(toLoadState<number[]>()));

    expect(states).toEqual([{ status: 'loading' }]);
    expect(error).toBe(unauthorized);
  });

  it('emits error when the source stays silent for 60 s', () => {
    vi.useFakeTimers();
    const { states } = collect((NEVER as Observable<number[]>).pipe(toLoadState<number[]>()));

    vi.advanceTimersByTime(59_999);
    expect(states).toEqual([{ status: 'loading' }]);

    vi.advanceTimersByTime(1);
    expect(states).toEqual([{ status: 'loading' }, { status: 'error' }]);
  });

  it('with previous data emits ready + refreshing instead of loading, then ready with the new data', () => {
    const { states } = collect(of([3]).pipe(toLoadState<number[]>([1, 2])));

    expect(states).toEqual([
      { status: 'ready', data: [1, 2], refreshing: true },
      { status: 'ready', data: [3] },
    ]);
  });

  it('with previous data keeps it and flags refreshFailed when the reload fails', () => {
    const reload = new Subject<number[]>();
    const { states } = collect(reload.pipe(toLoadState<number[]>([1, 2])));

    reload.error(new HttpErrorResponse({ status: 0 }));

    expect(states).toEqual([
      { status: 'ready', data: [1, 2], refreshing: true },
      { status: 'ready', data: [1, 2], refreshFailed: true },
    ]);
  });
});
