import { AppConfig } from '../config/app-config';
import { renderStartupError } from './startup-error';

export interface StartAppDeps {
  readonly load: () => Promise<AppConfig>;
  readonly bootstrap: (config: AppConfig) => Promise<unknown>;
  readonly errorTarget: HTMLElement;
}

/**
 * Loads the runtime config, then bootstraps Angular. Any failure — config or bootstrap —
 * replaces the page with an accessible error instead of leaving it blank (S-01-03 AC4).
 */
export async function startApp({ load, bootstrap, errorTarget }: StartAppDeps): Promise<void> {
  try {
    await bootstrap(await load());
  } catch (error) {
    renderStartupError(errorTarget, error);
  }
}
