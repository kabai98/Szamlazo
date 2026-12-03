import { Component, inject, signal } from '@angular/core';
import { TestBed } from '@angular/core/testing';
import { beforeEach, describe, expect, it, vi } from 'vitest';
import { ApiRequestError } from './api-client';
import { HouseholdApi } from './household-api';
import { HouseholdData } from './household-data';
import { HouseholdPage, HouseholdSummary } from './household.model';
import { SessionData } from './session-data';

@Component({ template: '' })
class StateHost {
  readonly households = inject(HouseholdData);
}

describe('Household selection and account isolation', () => {
  const household: HouseholdSummary = { id: 'one', name: 'Család', role: 'member', memberCount: 2, createdAtUtc: '' };
  const page = (items: HouseholdSummary[]): HouseholdPage => ({
    items,
    page: 1,
    pageSize: 50,
    totalCount: items.length,
  });
  const email = signal<string | null>('first@example.test');
  const api = { list: vi.fn(), get: vi.fn() };

  beforeEach(() => {
    email.set('first@example.test');
    api.list.mockReset().mockResolvedValue(page([household]));
    api.get.mockReset().mockResolvedValue({ ...household, members: [{ accountId: 'first' }], invitations: [] });
    TestBed.configureTestingModule({
      providers: [
        { provide: SessionData, useValue: { email } },
        { provide: HouseholdApi, useValue: api },
      ],
    });
  });

  it('hides the previous account memberships and selection immediately', async () => {
    const fixture = TestBed.createComponent(StateHost);
    await fixture.whenStable();
    const data = fixture.componentInstance.households;
    data.select(household);
    expect(data.choices()).toContainEqual(household);
    email.set('second@example.test');
    expect(data.choices()).toEqual([]);
    expect(data.selected()).toBeNull();
  });

  it('ignores a response started by the old account after account switching', async () => {
    const fixture = TestBed.createComponent(StateHost);
    await fixture.whenStable();
    const data = fixture.componentInstance.households;
    let resolve!: (value: HouseholdPage) => void;
    api.list.mockImplementationOnce(
      () =>
        new Promise<HouseholdPage>((done) => {
          resolve = done;
        }),
    );
    const oldRequest = data.reload();
    api.list.mockResolvedValue(page([]));
    email.set('second@example.test');
    await fixture.whenStable();
    resolve(page([household]));
    await oldRequest;
    expect(data.choices()).toEqual([]);
  });

  it('preserves the selected destination after a temporary network error', async () => {
    const fixture = TestBed.createComponent(StateHost);
    await fixture.whenStable();
    const data = fixture.componentInstance.households;
    data.select(household);
    api.list.mockRejectedValueOnce(new ApiRequestError(0, 'Nincs kapcsolat.'));
    await data.reload();
    expect(data.selected()?.id).toBe(household.id);
    expect(data.error()).toBe('Nincs kapcsolat.');
  });

  it('removes an inaccessible selection when membership has been revoked', async () => {
    const fixture = TestBed.createComponent(StateHost);
    await fixture.whenStable();
    const data = fixture.componentInstance.households;
    data.select(household);
    api.list.mockResolvedValue(page([]));
    api.get.mockRejectedValueOnce(new ApiRequestError(404, 'Nincs hozzáférés.'));
    await data.reload();
    expect(data.selected()).toBeNull();
    expect(data.choices()).toEqual([]);
  });

  it('refreshes permissions and the scope identity after a role change', async () => {
    const fixture = TestBed.createComponent(StateHost);
    await fixture.whenStable();
    const data = fixture.componentInstance.households;
    data.select(household);
    const originalScope = data.scopeKey();
    api.get.mockResolvedValue({ ...household, role: 'viewer', members: [{ accountId: 'first' }], invitations: [] });
    await data.reload();
    expect(data.canWrite()).toBe(false);
    expect(data.scopeKey()).not.toBe(originalScope);
  });
});
