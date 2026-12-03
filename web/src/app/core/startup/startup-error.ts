import { ConfigLoadError } from '../config/app-config';

/** Replaces the page with a static, accessible error. Error details go to the console only. */
export function renderStartupError(target: HTMLElement, error: unknown): void {
  console.error('TaskManager could not start', error);
  const isConfig = error instanceof ConfigLoadError;
  const section = document.createElement('section');
  section.setAttribute('role', 'alert');
  section.style.cssText = 'font-family: sans-serif; max-width: 36rem; margin: 4rem auto; padding: 0 1rem;';
  const heading = document.createElement('h1');
  heading.textContent = isConfig ? 'Configuration unavailable' : 'TaskManager could not start';
  const text = document.createElement('p');
  text.textContent = isConfig
    ? 'TaskManager could not load its configuration. Please try again in a few minutes.'
    : 'Something went wrong while starting TaskManager. Please reload the page or try again later.';
  section.append(heading, text);
  target.replaceChildren(section);
}
