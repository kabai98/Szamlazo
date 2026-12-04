import { ChangeDetectionStrategy, Component, computed, inject, linkedSignal, output, signal } from '@angular/core';
import { FormsModule } from '@angular/forms';
import { IonButton, IonSelect, IonSelectOption, IonSpinner, IonToggle } from '@ionic/angular';
import { ApiService } from '../core/api.service';
import type { AccountSettings } from '../core/models';

@Component({
  imports: [FormsModule, IonButton, IonSelect, IonSelectOption, IonSpinner, IonToggle],
  selector: 'app-account-settings',
  changeDetection: ChangeDetectionStrategy.OnPush,
  styleUrl: './account-settings.component.css',
  templateUrl: './account-settings.component.html',
})
export class AccountSettingsComponent {
  readonly api = inject(ApiService);
  readonly busyChange = output<boolean>();
  readonly busy = signal(false);
  readonly error = signal('');
  readonly message = signal('');
  readonly draft = linkedSignal<AccountSettings>(() => ({ ...(this.api.settings() ?? { defaultCategory: 'Egyéb', startPage: 'overview', keepOriginalFiles: false }) }));
  readonly changed = computed(() => this.draft().defaultCategory !== this.api.settings()?.defaultCategory ||
    this.draft().startPage !== this.api.settings()?.startPage || !!this.draft().keepOriginalFiles !== !!this.api.settings()?.keepOriginalFiles);

  setCategory(defaultCategory: string): void { this.draft.update(value => ({ ...value, defaultCategory })); this.message.set(''); }
  setStartPage(startPage: AccountSettings['startPage']): void { this.draft.update(value => ({ ...value, startPage })); this.message.set(''); }
  reset(): void { this.draft.set({ defaultCategory: 'Egyéb', startPage: 'overview', keepOriginalFiles: false }); this.message.set(''); }
  setKeepOriginalFiles(keepOriginalFiles: boolean): void { this.draft.update(value => ({ ...value, keepOriginalFiles })); this.message.set(''); }

  async save(): Promise<void> {
    if (!this.api.settings() || !this.changed()) return;
    await this.run(async () => {
      await this.api.saveSettings({ ...this.draft() });
      this.message.set('A beállításokat elmentettük.');
    });
  }

  async reload(): Promise<void> { await this.run(() => this.api.loadSettings()); }

  private async run(work: () => Promise<void>): Promise<void> {
    if (this.busy()) return;
    this.busy.set(true);
    this.busyChange.emit(true);
    this.error.set('');
    this.message.set('');
    try { await work(); }
    catch (error) { this.error.set(error instanceof Error ? error.message : 'A beállítások mentése nem sikerült.'); }
    finally { this.busy.set(false); this.busyChange.emit(false); }
  }
}
