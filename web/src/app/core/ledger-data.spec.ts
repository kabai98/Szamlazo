import { TestBed } from '@angular/core/testing';
import { computed, signal } from '@angular/core';
import { beforeEach, describe, expect, it, vi } from 'vitest';
import { ApiClient } from './api-client';
import { SessionData } from './session-data';
import { LedgerData } from './ledger-data';
import { Summary } from './ledger.model';
import { HouseholdData } from './household-data';
import { HouseholdSummary } from './household.model';

describe('Account-scoped dashboard state', () => {
  const session = { email: signal<string | null>('first@example.test') };
  const request = vi.fn();
  const selected = signal<HouseholdSummary | null>(null);
  const scopeKey = computed(() => selected()?.id ?? 'personal');
  const summary: Summary = {
    budget: null,
    total: 1200,
    previous: 0,
    expenses: [],
    days: [],
    weekdays: [],
    categories: [],
  };
  beforeEach(() => {
    session.email.set('first@example.test');
    request.mockReset();
    selected.set(null);
    TestBed.configureTestingModule({
      providers: [
        { provide: SessionData, useValue: session },
        { provide: ApiClient, useValue: { request } },
        { provide: HouseholdData, useValue: { selected, scopeKey, canWrite: signal(true) } },
      ],
    });
  });

  it('hides the previous account data immediately after logout or account change', async () => {
    request.mockResolvedValue(summary);
    const ledger = TestBed.inject(LedgerData);
    await ledger.refresh();
    expect(ledger.summary()?.total).toBe(1200);
    session.email.set(null);
    expect(ledger.summary()).toBeNull();
    session.email.set('second@example.test');
    expect(ledger.summary()).toBeNull();
  });

  it('discards a response started by the previous account', async () => {
    let resolve!: (value: Summary) => void;
    request.mockReturnValue(
      new Promise<Summary>((done) => {
        resolve = done;
      }),
    );
    const ledger = TestBed.inject(LedgerData);
    const loading = ledger.refresh();
    session.email.set('second@example.test');
    resolve(summary);
    await loading;
    expect(ledger.summary()).toBeNull();
  });

  it('hides the old summary immediately when the household changes', async () => {
    request.mockResolvedValue(summary);
    const ledger = TestBed.inject(LedgerData);
    await ledger.refresh();
    selected.set({ id: 'household-two', name: 'Másik háztartás', role: 'member', memberCount: 2, createdAtUtc: '' });
    expect(ledger.summary()).toBeNull();
  });
});
