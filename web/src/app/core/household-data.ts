import { Injectable, computed, effect, inject, signal, untracked } from '@angular/core';
import { HouseholdApi } from './household-api';
import { HouseholdSummary } from './household.model';
import { SessionData, errorText } from './session-data';
import { ApiRequestError } from './api-client';

@Injectable({ providedIn: 'root' })
export class HouseholdData {
  private readonly api = inject(HouseholdApi);
  private readonly session = inject(SessionData);
  private readonly selection = signal<{ owner: string; value: HouseholdSummary } | null>(null);
  private readonly loaded = signal<{ owner: string; items: HouseholdSummary[] } | null>(null);
  private version = 0;
  readonly error = signal('');
  readonly selected = computed(() =>
    this.selection()?.owner === this.session.email() ? (this.selection()?.value ?? null) : null,
  );
  readonly choices = computed(() => {
    const items = this.loaded()?.owner === this.session.email() ? (this.loaded()?.items ?? []) : [];
    const selected = this.selected();
    return selected && !items.some((value) => value.id === selected.id) ? [selected, ...items] : items;
  });
  readonly canWrite = computed(() => !this.selected() || this.selected()?.role !== 'viewer');
  readonly scopeKey = computed(
    () => `${this.session.email() ?? ''}:${this.selected()?.id ?? 'personal'}:${this.selected()?.role ?? ''}`,
  );

  constructor() {
    effect(() => {
      const owner = this.session.email();
      untracked(() => {
        this.version++;
        this.selection.set(null);
        this.loaded.set(null);
        this.error.set('');
        if (owner) void this.reload();
      });
    });
  }

  select(value: HouseholdSummary | null): void {
    const owner = this.session.email();
    this.selection.set(owner && value ? { owner, value } : null);
  }

  async reload(): Promise<void> {
    const owner = this.session.email();
    const version = ++this.version;
    if (!owner) return;
    this.error.set('');
    try {
      const page = await this.api.list(1, 50);
      if (version !== this.version || owner !== this.session.email()) return;
      this.loaded.set({ owner, items: page.items });
      const selected = this.selected();
      if (selected) {
        const detail = await this.api.get(selected.id);
        if (version !== this.version || owner !== this.session.email()) return;
        if (this.selected()?.id === selected.id)
          this.select({ ...selected, name: detail.name, role: detail.role, memberCount: detail.members.length });
      }
    } catch (error) {
      if (version === this.version && owner === this.session.email()) {
        if (error instanceof ApiRequestError && (error.status === 403 || error.status === 404)) this.select(null);
        this.error.set(errorText(error));
      }
    }
  }
}
