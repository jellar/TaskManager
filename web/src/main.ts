import { bootstrapApplication } from '@angular/platform-browser';
import { App } from './app/app';
import { createAppConfig } from './app/app.config';
import { ConfigLoadError, loadAppConfig, renderConfigError } from './app/core/config/app-config';

loadAppConfig()
  .then((config) => bootstrapApplication(App, createAppConfig(config)))
  .catch((error: unknown) => {
    if (error instanceof ConfigLoadError) {
      renderConfigError(document.body, error);
    } else {
      console.error(error);
    }
  });
