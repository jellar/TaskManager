import { provideRouter } from '@angular/router';
import { render, screen, within } from '@testing-library/angular';
import axe from 'axe-core';
import { Shell } from './shell';
import { routes } from '../../app.routes';

describe('S-01-03 app shell', () => {
  async function renderShell() {
    return render(Shell, { providers: [provideRouter(routes)] });
  }

  it('shows a header with the product name and a user menu', async () => {
    await renderShell();

    const header = screen.getByRole('banner');
    expect(within(header).getByText('TaskManager')).toBeTruthy();
    expect(within(header).getByRole('button', { name: 'User menu' })).toBeTruthy();
  });

  it('shows side navigation with a Home link', async () => {
    await renderShell();

    const nav = screen.getByRole('navigation', { name: 'Main' });
    expect(within(nav).getByRole('link', { name: 'Home' }).getAttribute('href')).toBe('/');
  });

  it('renders routed content inside the main landmark', async () => {
    const { container } = await renderShell();

    expect(container.querySelector('main router-outlet')).not.toBeNull();
  });

  it('has no serious or critical accessibility violations', async () => {
    const { container } = await renderShell();

    const result = await axe.run(container, { resultTypes: ['violations'] });
    const blocking = result.violations.filter((v) => v.impact === 'serious' || v.impact === 'critical');
    expect(blocking.map((v) => `${v.id}: ${v.help}`)).toEqual([]);
  });
});
