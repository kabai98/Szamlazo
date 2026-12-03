import { Component, computed, effect, inject, signal, untracked } from '@angular/core';
import { FormsModule } from '@angular/forms';
import { ActivatedRoute, Router, RouterLink } from '@angular/router';
import { toSignal } from '@angular/core/rxjs-interop';
import { SessionData, errorText } from '../../core/session-data';

@Component({
  selector: 'app-auth-page',
  imports: [FormsModule, RouterLink],
  templateUrl: './auth-page.html',
  styleUrl: './auth-page.css',
})
export class AuthPage {
  private readonly session = inject(SessionData);
  private readonly router = inject(Router);
  private readonly routeData = toSignal(inject(ActivatedRoute).data);
  readonly mode = computed<'login' | 'register'>(() =>
    this.routeData()?.['mode'] === 'register' ? 'register' : 'login',
  );
  readonly busy = signal(false);
  readonly error = signal(this.session.error());
  credentials = { email: '', password: '' };

  constructor() {
    effect(() => {
      this.mode();
      untracked(() => {
        this.credentials.password = '';
        this.error.set(this.session.error());
      });
    });
  }

  async authenticate(): Promise<void> {
    if (this.busy()) return;
    this.busy.set(true);
    this.error.set('');
    try {
      await this.session.authenticate(this.mode(), this.credentials);
      this.credentials.password = '';
      const destination =
        this.session.pendingInvitationUrl() || '/' + (this.session.settings()?.startPage ?? 'overview');
      this.session.pendingInvitationUrl.set('');
      await this.router.navigateByUrl(destination);
    } catch (error) {
      this.error.set(errorText(error));
    } finally {
      this.busy.set(false);
    }
  }
}
