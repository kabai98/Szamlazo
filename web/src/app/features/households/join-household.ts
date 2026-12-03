import { Component, effect, inject, signal } from '@angular/core';
import { form, FormField, maxLength, pattern, required } from '@angular/forms/signals';
import { ActivatedRoute, Router, RouterLink } from '@angular/router';
import { toSignal } from '@angular/core/rxjs-interop';
import { HouseholdApi } from '../../core/household-api';
import { HouseholdData } from '../../core/household-data';
import { errorText } from '../../core/session-data';
@Component({
  selector: 'app-join-household',
  imports: [FormField, RouterLink],
  templateUrl: './join-household.html',
  styleUrl: './households.css',
})
export class JoinHousehold {
  private readonly api = inject(HouseholdApi);
  private readonly households = inject(HouseholdData);
  private readonly router = inject(Router);
  private readonly fragment = toSignal(inject(ActivatedRoute).fragment);
  readonly model = signal({ token: '' });
  readonly invitationForm = form(this.model, (path) => {
    required(path.token);
    maxLength(path.token, 64);
    pattern(path.token, /^[a-fA-F0-9]{64}$/);
  });
  readonly busy = signal(false);
  readonly error = signal('');
  constructor() {
    effect(() => {
      this.model.set({ token: this.fragment() ?? '' });
    });
  }
  async accept(): Promise<void> {
    if (this.busy() || this.invitationForm().invalid()) return;
    this.busy.set(true);
    this.error.set('');
    try {
      const result = await this.api.accept(this.model().token);
      await this.households.reload();
      await this.router.navigate(['/households', result.id], { replaceUrl: true });
    } catch (error) {
      this.error.set(errorText(error));
    } finally {
      this.busy.set(false);
    }
  }
}
