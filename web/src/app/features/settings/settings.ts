import { Component, inject, signal } from '@angular/core';
import { AccountSettingsComponent } from './account-settings.component';
import { SessionData, errorText } from '../../core/session-data';
import { AccountSettings } from '../../core/account-settings.model';

@Component({ selector: 'app-settings', imports: [AccountSettingsComponent], templateUrl: './settings.html' })
export class Settings {
  readonly session = inject(SessionData);
  readonly busy = signal(false);
  readonly error = signal('');
  readonly message = signal('');

  async save(settings: AccountSettings): Promise<void> {
    await this.run(async () => {
      await this.session.saveSettings(settings);
      this.message.set('A beállításokat elmentettük.');
    });
  }
  async reload(): Promise<void> {
    await this.run(() => this.session.reloadSettings());
  }
  private async run(work: () => Promise<void>): Promise<void> {
    if (this.busy()) return;
    this.busy.set(true);
    this.error.set('');
    this.message.set('');
    try {
      await work();
    } catch (error) {
      this.error.set(errorText(error));
    } finally {
      this.busy.set(false);
    }
  }
}
