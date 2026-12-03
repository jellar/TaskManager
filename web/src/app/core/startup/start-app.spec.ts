import { ConfigLoadError } from '../config/app-config';
import { startApp } from './start-app';

const config = { apiBaseUrl: '', region: 'local', environment: 'local' };

describe('S-01-03 startup', () => {
  let target: HTMLElement;
  beforeEach(() => {
    target = document.createElement('div');
    vi.spyOn(console, 'error').mockImplementation(() => undefined);
  });
  afterEach(() => vi.restoreAllMocks());

  it('bootstraps with the loaded config and renders no error', async () => {
    const bootstrap = vi.fn(async () => undefined);

    await startApp({ load: async () => config, bootstrap, errorTarget: target });

    expect(bootstrap).toHaveBeenCalledWith(config);
    expect(target.querySelector('[role="alert"]')).toBeNull();
  });

  it('shows "Configuration unavailable" when the config cannot be loaded', async () => {
    const bootstrap = vi.fn();

    await startApp({ load: async () => { throw new ConfigLoadError('HTTP 404'); }, bootstrap, errorTarget: target });

    expect(bootstrap).not.toHaveBeenCalled();
    expect(target.querySelector('[role="alert"] h1')?.textContent).toBe('Configuration unavailable');
  });

  it('shows a startup error instead of a blank page when bootstrapping fails', async () => {
    const bootstrap = vi.fn(async () => { throw new Error('NG0201: secret internal detail'); });

    await startApp({ load: async () => config, bootstrap, errorTarget: target });

    expect(target.querySelector('[role="alert"] h1')?.textContent).toBe('TaskManager could not start');
    expect(target.textContent).not.toContain('NG0201');
  });
});
