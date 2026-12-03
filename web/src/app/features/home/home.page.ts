import { ChangeDetectionStrategy, Component } from '@angular/core';

/** Home page placeholder; S-01-07 adds the API status from GET /api/v1/ping. */
@Component({
  selector: 'app-home-page',
  template: `
    <h1>Home</h1>
    <p>Welcome to TaskManager.</p>
  `,
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class HomePage {}
