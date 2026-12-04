import { ChangeDetectionStrategy, Component, computed, input, linkedSignal, output } from '@angular/core';
import { FormsModule } from '@angular/forms';
import { AccountSettings, DEFAULT_ACCOUNT_SETTINGS } from '../../core/account-settings.model';

@Component({
  imports: [FormsModule],
  selector: 'app-account-settings',
  changeDetection: ChangeDetectionStrategy.OnPush,
  styleUrl: './account-settings.component.css',
  templateUrl: './account-settings.component.html',
})
export class AccountSettingsComponent {
  readonly settings = input<AccountSettings | null>(null);
  readonly categories = input.required<string[]>();
  readonly email = input.required<string>();
  readonly busy = input(false);
  readonly saved = output<AccountSettings>();
  readonly retried = output<void>();
  readonly draft = linkedSignal(() => ({ ...(this.settings() ?? DEFAULT_ACCOUNT_SETTINGS) }));
  readonly changed = computed(
    () =>
      this.draft().defaultCategory !== this.settings()?.defaultCategory ||
      this.draft().startPage !== this.settings()?.startPage ||
      !!this.draft().keepOriginalFiles !== !!this.settings()?.keepOriginalFiles,
  );

  setCategory(defaultCategory: string): void {
    this.draft.update((value) => ({ ...value, defaultCategory }));
  }
  setStartPage(startPage: AccountSettings['startPage']): void {
    this.draft.update((value) => ({ ...value, startPage }));
  }
  reset(): void {
    this.draft.set({ ...DEFAULT_ACCOUNT_SETTINGS });
  }
  setKeepOriginalFiles(keepOriginalFiles: boolean): void {
    this.draft.update((value) => ({ ...value, keepOriginalFiles }));
  }
  submit(): void {
    if (this.settings() && !this.busy() && this.changed()) this.saved.emit({ ...this.draft() });
  }
}
