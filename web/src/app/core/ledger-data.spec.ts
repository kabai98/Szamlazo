import { TestBed } from '@angular/core/testing';
import { signal } from '@angular/core';
import { beforeEach, describe, expect, it, vi } from 'vitest';
import { ApiClient } from './api-client';
import { SessionData } from './session-data';
import { LedgerData } from './ledger-data';
import { Summary } from './ledger.model';

describe('Account-scoped dashboard state', () => {
  const session = { email: signal<string | null>('first@example.test') };
  const request = vi.fn();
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
    TestBed.configureTestingModule({
      providers: [
        { provide: SessionData, useValue: session },
        { provide: ApiClient, useValue: { request } },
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
});
