import { ApplicationConfig, provideBrowserGlobalErrorListeners } from '@angular/core';
import { provideHttpClient, withFetch, withInterceptors } from '@angular/common/http';
import { provideRouter } from '@angular/router';
import { provideApiConfiguration } from './api/api-configuration';
import { APP_CONFIG, AppConfig } from './core/config/app-config';
import { correlationIdInterceptor } from './core/http/correlation-id.interceptor';
import { routes } from './app.routes';

/** Builds the root providers once the runtime config is known (see main.ts). */
export function createAppConfig(config: AppConfig): ApplicationConfig {
  return {
    providers: [
      provideBrowserGlobalErrorListeners(),
      provideRouter(routes),
      provideHttpClient(withFetch(), withInterceptors([correlationIdInterceptor])),
      provideApiConfiguration(config.apiBaseUrl),
      { provide: APP_CONFIG, useValue: config },
    ],
  };
}
