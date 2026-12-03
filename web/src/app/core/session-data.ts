import { Injectable, effect, inject, signal, untracked } from '@angular/core';
import { Router } from '@angular/router';
import { ApiClient } from './api-client';
import { AccountSettings } from './account-settings.model';

@Injectable({ providedIn: 'root' })
export class SessionData {
  private readonly api = inject(ApiClient);
  private readonly router = inject(Router);
  readonly email = signal<string | null>(null);
  readonly categories = signal<string[]>([]);
  readonly settings = signal<AccountSettings | null>(null);
  readonly error = signal('');
  readonly pendingInvitationUrl = signal('');

  constructor() {
    effect(() => {
      const expired = this.api.expired();
      untracked(() => {
        if (!expired || !this.email()) return;
        this.clear();
        void this.router.navigateByUrl('/login');
        void this.load().catch((error) => this.error.set(errorText(error)));
      });
    });
  }

  async initialize(): Promise<void> {
    try {
      await this.load();
    } catch (error) {
      this.error.set(errorText(error));
    }
  }

  async load(): Promise<void> {
    const session = await this.api.request<{ email: string | null; csrf: string; categories: string[] }>('/session');
    this.api.csrf = session.csrf;
    this.email.set(session.email);
    this.categories.set(session.categories);
    this.settings.set(null);
    if (session.email) {
      try {
        await this.reloadSettings();
      } catch (error) {
        this.error.set(errorText(error));
      }
    }
  }

  async authenticate(mode: 'login' | 'register', credentials: { email: string; password: string }): Promise<void> {
    this.error.set('');
    await this.api.request('/' + mode, 'POST', credentials);
    await this.load();
  }

  async logout(): Promise<void> {
    await this.api.request('/logout', 'POST');
    this.clear();
    await this.router.navigateByUrl('/login');
    await this.load();
  }

  async reloadSettings(): Promise<void> {
    this.settings.set(await this.api.request<AccountSettings>('/settings'));
  }
  async saveSettings(settings: AccountSettings): Promise<void> {
    await this.api.request('/settings', 'PUT', settings);
    this.settings.set({ ...settings });
  }

  private clear(): void {
    this.email.set(null);
    this.settings.set(null);
    this.error.set('');
  }
}

export const errorText = (error: unknown): string =>
  error instanceof Error ? error.message : 'Váratlan hiba történt.';
