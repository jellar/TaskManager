import { bootstrapApplication } from '@angular/platform-browser';
import { App } from './app/app';
import { createAppConfig } from './app/app.config';
import { loadAppConfig } from './app/core/config/app-config';
import { startApp } from './app/core/startup/start-app';

void startApp({
  load: () => loadAppConfig(),
  bootstrap: (config) => bootstrapApplication(App, createAppConfig(config)),
  errorTarget: document.body,
});
