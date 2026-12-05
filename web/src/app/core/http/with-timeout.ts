export class TimeoutError extends Error {
  override readonly name = 'TimeoutError';
}

/**
 * Rejects with {@link TimeoutError} when <paramref name="promise"/> has not settled within <paramref name="ms"/>.
 * Used for status checks so a stalled connection ends in an error the user can retry (S-01-07).
 */
export function withTimeout<T>(promise: Promise<T>, ms: number): Promise<T> {
  let timer: ReturnType<typeof setTimeout> | undefined;
  const timeout = new Promise<never>((_, reject) => {
    timer = setTimeout(() => reject(new TimeoutError(`No response within ${ms} ms`)), ms);
  });
  return Promise.race([promise, timeout]).finally(() => clearTimeout(timer));
}
