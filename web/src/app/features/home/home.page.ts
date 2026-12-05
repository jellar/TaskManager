import { ChangeDetectionStrategy, Component, inject, resource } from '@angular/core';
import { MatButtonModule } from '@angular/material/button';
import { Api } from '../../api/api';
import { ping } from '../../api/fn/platform/ping';
import { withTimeout } from '../../core/http/with-timeout';

/** A stalled request (e.g. a dead API behind a proxy) ends in the error state after this. */
export const STATUS_TIMEOUT_MS = 10_000;

/** Home page with the API status from GET /api/v1/ping via the generated client (S-01-07). */
@Component({
  selector: 'app-home-page',
  imports: [MatButtonModule],
  template: `
    <h1>Home</h1>
    <p>Welcome to TaskManager.</p>

    <section aria-labelledby="api-status-heading">
      <h2 id="api-status-heading">API status</h2>
      @if (status.isLoading()) {
        <p data-testid="api-status-loading" role="status">Checking API…</p>
      } @else if (status.error()) {
        <div data-testid="api-status-error" role="alert">
          <p>The API is not reachable right now.</p>
          <button mat-flat-button type="button" (click)="status.reload()">Retry</button>
        </div>
      } @else if (status.value(); as result) {
        <p data-testid="api-status-ok" role="status">API status: {{ result.status }} · {{ result.region }}</p>
      }
    </section>
  `,
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class HomePage {
  private readonly api = inject(Api);

  protected readonly status = resource({ loader: () => withTimeout(this.api.invoke(ping), STATUS_TIMEOUT_MS) });
}
