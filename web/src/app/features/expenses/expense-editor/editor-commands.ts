import { Injectable, signal } from '@angular/core';
import { Dialog, Expense } from '../../../core/ledger.model';
@Injectable()
export class EditorCommands {
  readonly request = signal<{ kind: Dialog; existing?: Expense } | null>(null);
  readonly busy = signal(false);
  open(kind: Dialog, existing?: Expense): void {
    if (!this.busy()) this.request.set({ kind, existing });
  }
}
