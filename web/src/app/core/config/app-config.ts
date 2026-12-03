import { InjectionToken } from '@angular/core';

/** Runtime configuration served as /config.json by each stamp (design PRD-01 §5). */
export interface AppConfig {
  /** API origin; empty string means same origin (local dev proxy). */
  readonly apiBaseUrl: string;
  /** Stamp region, e.g. "westeurope" (ADR-0003). */
  readonly region: string;
  /** Environment name, e.g. "local", "staging", "production". */
  readonly environment: string;
}

export const APP_CONFIG = new InjectionToken<AppConfig>('APP_CONFIG');

export class ConfigLoadError extends Error {
  override readonly name = 'ConfigLoadError';
}

const isNonEmptyString = (v: unknown): v is string => typeof v === 'string' && v.trim().length > 0;

function isAllowedApiBaseUrl(value: string): boolean {
  if (value === '') return true;
  try {
    const url = new URL(value);
    return url.protocol === 'https:' || (url.protocol === 'http:' && url.hostname === 'localhost');
  } catch {
    return false;
  }
}

/** Validates untrusted JSON into an AppConfig; throws ConfigLoadError when invalid. */
export function parseAppConfig(value: unknown): AppConfig {
  if (typeof value !== 'object' || value === null) {
    throw new ConfigLoadError('config.json is not an object');
  }
  const { apiBaseUrl, region, environment } = value as Record<string, unknown>;
  if (typeof apiBaseUrl !== 'string' || !isAllowedApiBaseUrl(apiBaseUrl)) {
    throw new ConfigLoadError('config.json apiBaseUrl must be empty or an absolute https URL');
  }
  if (!isNonEmptyString(region) || !isNonEmptyString(environment)) {
    throw new ConfigLoadError('config.json region and environment are required');
  }
  return { apiBaseUrl: apiBaseUrl.replace(/\/+$/, ''), region, environment };
}

/** Loads /config.json before Angular bootstraps, so one build artifact serves every stamp. */
export async function loadAppConfig(fetchFn: typeof fetch = fetch, url = '/config.json'): Promise<AppConfig> {
  let response: Response;
  try {
    response = await fetchFn(url, { cache: 'no-store' });
  } catch (error) {
    throw new ConfigLoadError(`Could not fetch ${url}`, { cause: error });
  }
  if (!response.ok) {
    throw new ConfigLoadError(`HTTP ${response.status} at ${url}`);
  }
  let body: unknown;
  try {
    body = await response.json();
  } catch (error) {
    throw new ConfigLoadError(`${url} is not valid JSON`, { cause: error });
  }
  return parseAppConfig(body);
}

/** Replaces the page with a static, accessible error. Error details go to the console only. */
export function renderConfigError(target: HTMLElement, error: unknown): void {
  console.error('TaskManager could not start', error);
  const section = document.createElement('section');
  section.setAttribute('role', 'alert');
  section.style.cssText = 'font-family: sans-serif; max-width: 36rem; margin: 4rem auto; padding: 0 1rem;';
  const heading = document.createElement('h1');
  heading.textContent = 'Configuration unavailable';
  const text = document.createElement('p');
  text.textContent = 'TaskManager could not load its configuration. Please try again in a few minutes.';
  section.append(heading, text);
  target.replaceChildren(section);
}
