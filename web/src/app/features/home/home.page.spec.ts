import { provideHttpClient, withInterceptors } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { TestBed } from '@angular/core/testing';
import { render, screen } from '@testing-library/angular';
import userEvent from '@testing-library/user-event';
import { provideApiConfiguration } from '../../api/api-configuration';
import { HomePage, STATUS_TIMEOUT_MS } from './home.page';

const ok = { status: 'ok', version: '1.0.0', region: 'westeurope' };

describe('S-01-07 Home page API status', () => {
  async function renderHome() {
    await render(HomePage, {
      providers: [provideHttpClient(withInterceptors([])), provideHttpClientTesting(), provideApiConfiguration('')],
    });
    return TestBed.inject(HttpTestingController);
  }

  afterEach(() => TestBed.inject(HttpTestingController).verify());

  it('shows a loading state while the API is checked', async () => {
    const http = await renderHome();

    expect(screen.getByTestId('api-status-loading').textContent).toContain('Checking API');
    http.expectOne('/api/v1/ping').flush(ok);
  });

  it('shows "API status: ok" and the region from GET /api/v1/ping', async () => {
    const http = await renderHome();

    http.expectOne('/api/v1/ping').flush(ok);

    expect((await screen.findByTestId('api-status-ok')).textContent).toContain('API status: ok · westeurope');
  });

  it('shows the error state when the API does not answer in time (stalled request)', async () => {
    // shouldAdvanceTime keeps Testing Library's own timers moving while we jump ahead.
    vi.useFakeTimers({ shouldAdvanceTime: true });
    try {
      const { fixture } = await render(HomePage, {
        providers: [provideHttpClient(), provideHttpClientTesting(), provideApiConfiguration('')],
      });
      const pending = TestBed.inject(HttpTestingController).expectOne('/api/v1/ping');

      await vi.advanceTimersByTimeAsync(STATUS_TIMEOUT_MS);
      await fixture.whenStable();

      expect(screen.getByTestId('api-status-error')).toBeTruthy();
      pending.flush(ok); // late answer after the timeout is ignored
    } finally {
      vi.useRealTimers();
    }
  });

  it('shows an error with Retry when the API is down, and recovers on retry', async () => {
    const http = await renderHome();
    http.expectOne('/api/v1/ping').flush('down', { status: 503, statusText: 'Service Unavailable' });

    const alert = await screen.findByTestId('api-status-error');
    expect(alert.getAttribute('role')).toBe('alert');
    await userEvent.click(screen.getByRole('button', { name: 'Retry' }));
    http.expectOne('/api/v1/ping').flush(ok);

    expect((await screen.findByTestId('api-status-ok')).textContent).toContain('API status: ok');
  });
});
