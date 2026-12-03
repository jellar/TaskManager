import { ApplicationConfig, provideBrowserGlobalErrorListeners } from '@angular/core';
import { provideHttpClient, withFetch } from '@angular/common/http';
import { provideRouter } from '@angular/router';
import { APP_CONFIG, AppConfig } from './core/config/app-config';
import { routes } from './app.routes';

/** Builds the root providers once the runtime config is known (see main.ts). */
export function createAppConfig(config: AppConfig): ApplicationConfig {
  return {
    providers: [
      provideBrowserGlobalErrorListeners(),
      provideRouter(routes),
      provideHttpClient(withFetch()),
      { provide: APP_CONFIG, useValue: config },
    ],
  };
}
