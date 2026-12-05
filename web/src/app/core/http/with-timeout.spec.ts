import { TimeoutError, withTimeout } from './with-timeout';

describe('S-01-07 withTimeout', () => {
  beforeEach(() => vi.useFakeTimers());
  afterEach(() => vi.useRealTimers());

  it('resolves with the value when the promise settles in time', async () => {
    await expect(withTimeout(Promise.resolve('ok'), 1000)).resolves.toBe('ok');
  });

  it('rejects with TimeoutError when the promise does not settle in time', async () => {
    const pending = withTimeout(new Promise<never>(() => undefined), 1000);
    const assertion = expect(pending).rejects.toBeInstanceOf(TimeoutError);

    await vi.advanceTimersByTimeAsync(1000);

    await assertion;
  });
});
