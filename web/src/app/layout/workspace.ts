import { Component, computed, inject, signal } from '@angular/core';
import { Router, RouterLink, RouterLinkActive, RouterOutlet, NavigationEnd } from '@angular/router';
import { toSignal } from '@angular/core/rxjs-interop';
import { filter, map } from 'rxjs';
import { HouseholdData } from '../core/household-data';
import { SessionData, errorText } from '../core/session-data';
import { LedgerData } from '../core/ledger-data';
import { ExpenseEditor } from '../features/expenses/expense-editor/expense-editor';
import { EditorCommands } from '../features/expenses/expense-editor/editor-commands';
@Component({
  selector: 'app-workspace',
  imports: [RouterOutlet, RouterLink, RouterLinkActive, ExpenseEditor],
  providers: [EditorCommands],
  templateUrl: './workspace.html',
})
export class Workspace {
  readonly session = inject(SessionData);
  readonly ledger = inject(LedgerData);
  readonly households = inject(HouseholdData);
  readonly editor = inject(EditorCommands);
  private readonly router = inject(Router);
  readonly signingOut = signal(false);
  readonly error = signal('');
  readonly url = toSignal(
    this.router.events.pipe(
      filter((event) => event instanceof NavigationEnd),
      map((event) => event.urlAfterRedirects),
    ),
    { initialValue: this.router.url },
  );
  readonly pages = [
    {
      path: '/households',
      label: 'Háztartások',
      icon: '⌂',
      description: 'Közös háztartások, tagok és meghívók kezelése.',
    },
    { path: '/overview', label: 'Áttekintés', icon: '▦', description: 'Kiadásaid és havi költségkereted egy helyen.' },
    {
      path: '/expenses',
      label: 'Kiadások',
      icon: '≡',
      description: 'Keresd vissza vagy szerkeszd a mentett kiadásokat.',
    },
    {
      path: '/analysis',
      label: 'Költéselemzés',
      menuLabel: 'Elemzés',
      icon: '▥',
      description: 'Kövesd, mire és mely napokon költesz többet.',
    },
    {
      path: '/products',
      label: 'Termékek',
      icon: '▤',
      description: 'Szűrd a blokkjaid tételeit terméknév és bolt szerint.',
    },
    { path: '/settings', label: 'Beállítások', icon: '⚙', description: 'A fiókod alapértelmezései weben és mobilon.' },
  ];
  readonly page = computed(
    () =>
      this.pages.find(
        (page) =>
          this.url().split('?')[0] === page.path ||
          (page.path === '/households' && this.url().startsWith('/households/')),
      ) ?? this.pages[0],
  );

  selectHousehold(id: string): void {
    if (this.editor.busy()) return;
    this.households.select(this.households.choices().find((value) => value.id === id) ?? null);
  }
  async logout(): Promise<void> {
    if (this.editor.busy() || this.signingOut()) return;
    this.signingOut.set(true);
    try {
      await this.session.logout();
    } catch (error) {
      this.error.set(errorText(error));
    } finally {
      this.signingOut.set(false);
    }
  }
}
