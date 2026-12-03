import { Injectable, computed, effect, inject, signal } from '@angular/core';
import { ApiClient } from './api-client';
import { SessionData, errorText } from './session-data';
import { Summary } from './ledger.model';
import { today } from './formatting';

@Injectable({ providedIn: 'root' })
export class LedgerData {
  private readonly api = inject(ApiClient);
  private readonly session = inject(SessionData);
  private requestVersion = 0;
  private readonly loadedSummary = signal<{ owner: string; data: Summary } | null>(null);
  readonly summary = computed(() => {
    const loaded = this.loadedSummary();
    return loaded?.owner === this.session.email() ? (loaded?.data ?? null) : null;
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
      if (!this.session.email()) {
        this.requestVersion++;
        this.loadedSummary.set(null);
        this.message.set('');
        this.error.set('');
        this.loading.set(false);
      }
    });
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
    if (!owner) return;
    this.loading.set(true);
    this.error.set('');
    try {
      const data = await this.api.request<Summary>('/dashboard?month=' + this.month());
      if (version === this.requestVersion && owner === this.session.email()) this.loadedSummary.set({ owner, data });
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
