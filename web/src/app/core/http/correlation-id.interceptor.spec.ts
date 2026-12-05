import { HttpClient, provideHttpClient, withInterceptors } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { TestBed } from '@angular/core/testing';
import { APP_CONFIG } from '../config/app-config';
import { CORRELATION_HEADER, correlationIdInterceptor } from './correlation-id.interceptor';

describe('S-01-07 correlation ID interceptor', () => {
  function setup(apiBaseUrl: string) {
    TestBed.configureTestingModule({
      providers: [
        provideHttpClient(withInterceptors([correlationIdInterceptor])),
        provideHttpClientTesting(),
        { provide: APP_CONFIG, useValue: { apiBaseUrl, region: 'local', environment: 'local' } },
      ],
    });
    return { http: TestBed.inject(HttpClient), backend: TestBed.inject(HttpTestingController) };
  }

  it('adds a UUID X-Correlation-ID to same-origin API calls', () => {
    const { http, backend } = setup('');

    http.get('/api/v1/ping').subscribe();

    const id = backend.expectOne('/api/v1/ping').request.headers.get(CORRELATION_HEADER);
    expect(id).toMatch(/^[0-9a-f-]{36}$/);
  });

  it('adds it to calls to the configured API origin', () => {
    const { http, backend } = setup('https://api.example.test');

    http.get('https://api.example.test/api/v1/ping').subscribe();

    expect(backend.expectOne('https://api.example.test/api/v1/ping').request.headers.has(CORRELATION_HEADER)).toBe(true);
  });

  it('does not send it to other origins', () => {
    const { http, backend } = setup('https://api.example.test');

    http.get('https://cdn.example.test/file.json').subscribe();

    expect(backend.expectOne('https://cdn.example.test/file.json').request.headers.has(CORRELATION_HEADER)).toBe(false);
  });

  it.each(['//cdn.example.test/file.json', '/\\cdn.example.test/file.json'])(
    'does not send it to protocol-relative URLs on another host (%s)',
    (url) => {
      const { http, backend } = setup('');

      http.get(url).subscribe();

      expect(backend.expectOne(url).request.headers.has(CORRELATION_HEADER)).toBe(false);
    },
  );

  it('keeps an ID the caller already set', () => {
    const { http, backend } = setup('');

    http.get('/api/v1/ping', { headers: { [CORRELATION_HEADER]: 'caller-1' } }).subscribe();

    expect(backend.expectOne('/api/v1/ping').request.headers.get(CORRELATION_HEADER)).toBe('caller-1');
  });
});
