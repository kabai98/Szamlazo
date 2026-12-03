import { Injectable, computed, effect, inject, signal, untracked } from '@angular/core';
import { ApiClient } from './api-client';
import { SessionData, errorText } from './session-data';
import { Summary } from './ledger.model';
import { HouseholdData } from './household-data';
import { today } from './formatting';

@Injectable({ providedIn: 'root' })
export class LedgerData {
  private readonly api = inject(ApiClient);
  private readonly session = inject(SessionData);
  readonly households = inject(HouseholdData);
  readonly canWrite = this.households.canWrite;
  readonly contextKey = this.households.scopeKey;
  private requestVersion = 0;
  private readonly loadedSummary = signal<{ owner: string; scope: string; month: string; data: Summary } | null>(null);
  readonly summary = computed(() => {
    const loaded = this.loadedSummary();
    return loaded?.owner === this.session.email() &&
      loaded?.scope === this.contextKey() &&
      loaded?.month === this.month()
      ? (loaded?.data ?? null)
      : null;
  });
  readonly month = signal(today().slice(0, 7));
  readonly loading = signal(false);
  readonly error = signal('');
  readonly message = signal('');
  readonly monthLabel = computed(() =>
    new Intl.DateTimeFormat('hu-HU', { year: 'numeric', month: 'long', timeZone: 'UTC' }).format(
      new Date(this.month() + '-01T00:00:00Z'),
    ),
  );

  constructor() {
    effect(() => {
      const owner = this.session.email();
      this.contextKey();
      untracked(() => {
        this.requestVersion++;
        this.loadedSummary.set(null);
        this.message.set('');
        this.error.set('');
        this.loading.set(false);
        if (owner) void this.refresh();
      });
    });
  }

  apiPath(path: string, householdId: string | null = this.households.selected()?.id ?? null): string {
    return householdId ? '/households/' + householdId + path : path;
  }

  setMonth(value: string): void {
    if (!/^(19\d{2}|20\d{2})-\d{2}$/.test(value) || this.loading()) return;
    this.month.set(value);
    void this.refresh();
  }

  shiftMonth(offset: number): void {
    const date = new Date(this.month() + '-01T00:00:00Z');
    date.setUTCMonth(date.getUTCMonth() + offset);
    this.setMonth(date.toISOString().slice(0, 7));
  }

  async refresh(): Promise<void> {
    const version = ++this.requestVersion;
    const owner = this.session.email();
    const scope = this.contextKey();
    const month = this.month();
    const householdId = this.households.selected()?.id ?? null;
    if (!owner) return;
    this.loading.set(true);
    this.error.set('');
    try {
      const data = await this.api.request<Summary>(this.apiPath('/dashboard?month=' + month, householdId));
      if (
        version === this.requestVersion &&
        owner === this.session.email() &&
        scope === this.contextKey() &&
        month === this.month()
      )
        this.loadedSummary.set({ owner, scope, month, data });
    } catch (error) {
      if (version === this.requestVersion) {
        this.loadedSummary.set(null);
        this.error.set(errorText(error));
      }
    } finally {
      if (version === this.requestVersion) this.loading.set(false);
    }
  }
}
