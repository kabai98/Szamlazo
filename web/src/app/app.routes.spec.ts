import { TestBed } from '@angular/core/testing';
import { Router, provideRouter } from '@angular/router';
import { RouterTestingHarness } from '@angular/router/testing';
import { signal } from '@angular/core';
import { beforeEach, describe, expect, it, vi } from 'vitest';
import { routes } from './app.routes';
import { ApiClient } from './core/api-client';
import { SessionData } from './core/session-data';
import { HouseholdData } from './core/household-data';

describe('Page navigation', () => {
  let session: SessionData;
  beforeEach(() => {
    TestBed.configureTestingModule({
      providers: [
        provideRouter(routes),
        {
          provide: HouseholdData,
          useValue: {
            choices: signal([]),
            selected: signal(null),
            error: signal(''),
            canWrite: signal(true),
            scopeKey: signal('personal'),
            reload: vi.fn().mockResolvedValue(undefined),
          },
        },
        {
          provide: ApiClient,
          useValue: {
            expired: signal(0),
            request: vi.fn().mockResolvedValue({
              budget: null,
              total: 0,
              previous: 0,
              expenses: [],
              days: [],
              weekdays: [],
              categories: [],
            }),
          },
        },
      ],
    });
    session = TestBed.inject(SessionData);
  });

  it('redirects an anonymous visitor from expenses to the login form', async () => {
    const harness = await RouterTestingHarness.create('/expenses');
    expect(TestBed.inject(Router).url).toBe('/login');
    expect(harness.routeNativeElement?.querySelector('h2')?.textContent).toBe('Bejelentkezés');
    expect(harness.routeNativeElement?.querySelector('input[type="password"]')).toBeTruthy();
  });

  it('switches between login and registration using their URLs', async () => {
    const harness = await RouterTestingHarness.create('/login');
    await harness.navigateByUrl('/register');
    expect(harness.routeNativeElement?.querySelector('h2')?.textContent).toBe('Fiók létrehozása');
    expect(harness.routeNativeElement?.querySelector('input[type="password"]')?.getAttribute('autocomplete')).toBe(
      'new-password',
    );
    await harness.navigateByUrl('/login');
    expect(harness.routeNativeElement?.querySelector('h2')?.textContent).toBe('Bejelentkezés');
  });

  it('opens every authenticated page directly with its own heading', async () => {
    session.email.set('navigation@example.test');
    session.settings.set({ defaultCategory: 'Egyéb', startPage: 'overview' });
    const harness = await RouterTestingHarness.create();
    for (const [path, heading] of [
      ['/overview', 'Áttekintés'],
      ['/expenses', 'Kiadások'],
      ['/analysis', 'Költéselemzés'],
      ['/products', 'Termékek'],
      ['/settings', 'Beállítások'],
    ]) {
      await harness.navigateByUrl(path);
      expect(harness.routeNativeElement?.querySelector('h1')?.textContent).toBe(heading);
      expect(harness.routeNativeElement?.querySelector('nav [aria-current="page"]')?.getAttribute('href')).toBe(path);
    }
  });

  it('uses the saved start page for the root URL and an authenticated login visit', async () => {
    session.email.set('navigation@example.test');
    session.settings.set({ defaultCategory: 'Egyéb', startPage: 'expenses' });
    const harness = await RouterTestingHarness.create('/');
    expect(TestBed.inject(Router).url).toBe('/expenses');
    await harness.navigateByUrl('/login');
    expect(TestBed.inject(Router).url).toBe('/expenses');
  });
});
