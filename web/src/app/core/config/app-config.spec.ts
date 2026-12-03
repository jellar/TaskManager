import { ConfigLoadError, loadAppConfig, parseAppConfig } from './app-config';
import { renderStartupError } from '../startup/startup-error';

const valid = { apiBaseUrl: '', region: 'westeurope', environment: 'staging' };

function fakeFetch(response: Partial<Response> | Error): typeof fetch {
  return vi.fn(async () => {
    if (response instanceof Error) throw response;
    return response as Response;
  }) as unknown as typeof fetch;
}

describe('S-01-03 runtime config', () => {
  describe('parseAppConfig', () => {
    it('accepts a same-origin config (empty apiBaseUrl)', () => {
      expect(parseAppConfig(valid)).toEqual(valid);
    });

    it('accepts http://localhost for local development', () => {
      expect(parseAppConfig({ ...valid, apiBaseUrl: 'http://localhost:5080' }).apiBaseUrl).toBe('http://localhost:5080');
    });

    it('accepts an absolute https apiBaseUrl', () => {
      const cfg = { ...valid, apiBaseUrl: 'https://api.example.test' };
      expect(parseAppConfig(cfg).apiBaseUrl).toBe('https://api.example.test');
    });

    it.each([
      ['not an object', 'oops'],
      ['missing region', { apiBaseUrl: '', environment: 'staging' }],
      ['empty region', { ...valid, region: '' }],
      ['non-string environment', { ...valid, environment: 3 }],
      ['relative apiBaseUrl', { ...valid, apiBaseUrl: 'api' }],
      ['javascript: apiBaseUrl', { ...valid, apiBaseUrl: 'javascript:alert(1)' }],
      ['plain http to a non-local host', { ...valid, apiBaseUrl: 'http://api.example.test' }],
    ])('rejects %s', (_name, value) => {
      expect(() => parseAppConfig(value)).toThrow(ConfigLoadError);
    });
  });

  describe('loadAppConfig', () => {
    it('fetches /config.json without caching and returns the parsed config', async () => {
      const fetchFn = fakeFetch({ ok: true, status: 200, json: async () => valid });

      await expect(loadAppConfig(fetchFn)).resolves.toEqual(valid);
      expect(fetchFn).toHaveBeenCalledWith('/config.json', { cache: 'no-store' });
    });

    it('fails with ConfigLoadError when the file is missing', async () => {
      const fetchFn = fakeFetch({ ok: false, status: 404, json: async () => ({}) });
      await expect(loadAppConfig(fetchFn)).rejects.toBeInstanceOf(ConfigLoadError);
    });

    it('fails with ConfigLoadError when the network fails', async () => {
      await expect(loadAppConfig(fakeFetch(new TypeError('offline')))).rejects.toBeInstanceOf(ConfigLoadError);
    });

    it('fails with ConfigLoadError when the body is not JSON', async () => {
      const fetchFn = fakeFetch({ ok: true, status: 200, json: async () => { throw new SyntaxError('bad'); } });
      await expect(loadAppConfig(fetchFn)).rejects.toBeInstanceOf(ConfigLoadError);
    });
  });

  describe('renderStartupError', () => {
    it('shows an accessible message instead of a blank page, without error details', () => {
      vi.spyOn(console, 'error').mockImplementation(() => undefined);
      const host = document.createElement('div');

      renderStartupError(host, new ConfigLoadError('HTTP 404 at /config.json'));

      const alert = host.querySelector('[role="alert"]');
      expect(alert?.querySelector('h1')?.textContent).toBe('Configuration unavailable');
      expect(host.textContent).not.toContain('404');
    });
  });
});
