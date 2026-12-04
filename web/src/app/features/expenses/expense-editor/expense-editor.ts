import {
  Component,
  ChangeDetectorRef,
  ElementRef,
  effect,
  inject,
  untracked,
  OnDestroy,
  viewChild,
  signal,
} from '@angular/core';
import { FormsModule } from '@angular/forms';
import { ApiClient } from '../../../core/api-client';
import { LedgerData } from '../../../core/ledger-data';
import { SessionData, errorText } from '../../../core/session-data';
import { DEFAULT_ACCOUNT_SETTINGS } from '../../../core/account-settings.model';
import { Dialog, Expense } from '../../../core/ledger.model';
import { money, today } from '../../../core/formatting';
import { EditorCommands } from './editor-commands';
@Component({ selector: 'app-expense-editor', imports: [FormsModule], templateUrl: './expense-editor.html' })
export class ExpenseEditor implements OnDestroy {
  readonly editor = viewChild.required<ElementRef<HTMLDialogElement>>('editor');
  private readonly api = inject(ApiClient);
  private readonly change = inject(ChangeDetectorRef);
  readonly ledger = inject(LedgerData);
  readonly session = inject(SessionData);
  private readonly commands = inject(EditorCommands);
  readonly money = money;
  readonly busy = this.commands.busy;
  dialog: Dialog = 'expense';
  targetHouseholdId = '';
  readOnly = false;
  private openedBy: string | null = null;
  private budgetMonth = '';
  get targetLabel(): string {
    return (
      this.ledger.households.choices().find((value) => value.id === this.targetHouseholdId)?.name ??
      (this.targetHouseholdId ? 'Közös háztartás' : 'Személyes kiadásaim')
    );
  }
  editing = false;
  deleteTarget: Expense | null = null;
  rows: Expense[] = [];
  warnings: string[] = [];
  extracted = '';
  photoUrl = '';
  fileName = '';
  retainedDocument: { id: string; filename: string; sizeBytes: number } | null = null;
  budget: number | null = null;
  readonly error = signal('');

  constructor() {
    effect(() => {
      const request = this.commands.request();
      if (request) untracked(() => this.open(request.kind, request.existing));
    });
  }
  ngOnDestroy(): void {
    this.resetImport();
    this.commands.busy.set(false);
  }
  open(kind: Dialog, existing?: Expense): void {
    this.resetImport();
    this.dialog = kind;
    this.openedBy = this.session.email();
    this.budgetMonth = this.ledger.month();
    this.targetHouseholdId = existing ? (existing.householdId ?? '') : (this.ledger.households.selected()?.id ?? '');
    this.readOnly = existing?.canEdit === false;
    this.editing = !!existing;
    this.deleteTarget = null;
    this.error.set('');
    this.ledger.message.set('');
    this.rows = kind === 'expense' ? [existing ? structuredClone(existing) : this.newRow()] : [];
    this.budget = this.ledger.summary()?.budget ?? null;
    this.editor().nativeElement.showModal();
    this.change.markForCheck();
  }

  close(): void {
    if (this.busy()) return;
    this.editor().nativeElement.close();
  }

  resetEditor(): void {
    this.resetImport();
    this.rows = [];
    this.error.set('');
  }

  async upload(event: Event): Promise<void> {
    const input = event.target as HTMLInputElement;
    const file = input.files?.[0];
    input.value = '';
    if (!file) return;
    this.resetImport();
    this.rows = [];
    this.fileName = file.name;
    if (/\.(jpe?g|png|webp)$/i.test(file.name)) this.photoUrl = URL.createObjectURL(file);
    const data = new FormData();
    data.set('file', file);
    await this.action(async () => {
      const preview = await this.api.request<{
        rows: Omit<Expense, 'id'>[];
        warnings: string[];
        text: string | null;
        document?: { id: string; filename: string; sizeBytes: number } | null;
      }>('/import', 'POST', data);
      this.warnings = preview.warnings;
      this.extracted = preview.text ?? '';
      this.retainedDocument = preview.document ?? null;
      this.rows = preview.rows.map((row) => ({
        ...row,
        id: crypto.randomUUID(),
        merchant: row.merchant ?? '',
        date: row.date ?? '',
        storedDocumentId: preview.document?.id,
      }));
    });
  }

  itemTotal(row: Expense): number {
    return Math.round(row.items.reduce((total, item) => total + (item.amount ?? 0), 0) * 100) / 100;
  }

  async save(): Promise<void> {
    await this.action(async () => {
      if (this.readOnly || this.openedBy !== this.session.email())
        throw new Error('Ez a kiadás ebben a munkamenetben nem módosítható.');
      const target = this.targetHouseholdId || null;
      if (this.dialog === 'budget') {
        await this.api.request(this.ledger.apiPath('/budget', target), 'PUT', {
          month: this.budgetMonth,
          amount: this.budget,
        });
        this.ledger.message.set(this.budget == null ? 'A havi keretet töröltük.' : 'A havi keret elmentve.');
      } else if (this.deleteTarget) {
        await this.api.request(this.ledger.apiPath('/expenses/' + this.deleteTarget.id, target), 'DELETE');
        this.ledger.message.set('A kiadást töröltük.');
      } else {
        const first = this.rows[0];
        if (
          !first ||
          this.rows.some((row) => !row.merchant.trim() || !row.date || row.amount == null || row.amount <= 0)
        ) {
          throw new Error('Minden kiadáshoz adj meg nevet, dátumot és pozitív összeget.');
        }
        if (
          this.rows.some((row) =>
            row.items.some(
              (item) =>
                item.amount == null ||
                !Number.isFinite(item.amount) ||
                (item.kind === 'discount' ? item.amount >= 0 : item.amount < 0),
            ),
          )
        ) {
          throw new Error('A termék ára legalább 0 Ft, a kedvezmény összege negatív legyen.');
        }
        if (this.editing) await this.api.request(this.ledger.apiPath('/expenses/' + first.id, target), 'PUT', first);
        else await this.api.request(this.ledger.apiPath('/expenses', target), 'POST', this.rows);
        this.ledger.message.set(this.rows.length === 1 ? 'A kiadás elmentve.' : this.rows.length + ' kiadás elmentve.');
        if (this.rows.length === 1) this.ledger.month.set(first.date.slice(0, 7));
        else if (!this.rows.some((row) => row.date.startsWith(this.ledger.month() + '-')))
          this.ledger.month.set(first.date.slice(0, 7));
      }
      const destination = this.ledger.households.choices().find((value) => value.id === target);
      if (!target) this.ledger.households.select(null);
      else if (destination) this.ledger.households.select(destination);
      this.editor().nativeElement.close();
      await this.ledger.refresh();
    });
  }

  private newRow(): Expense {
    const currentDate = today();
    return {
      id: crypto.randomUUID(),
      merchant: '',
      date: currentDate.startsWith(this.ledger.month()) ? currentDate : this.ledger.month() + '-01',
      amount: null,
      category: this.session.settings()?.defaultCategory ?? DEFAULT_ACCOUNT_SETTINGS.defaultCategory,
      source: 'manual',
      items: [],
    };
  }

  private resetImport(): void {
    if (this.retainedDocument && this.session.email() === this.openedBy) {
      void this.api.request('/import/' + this.retainedDocument.id + '/original', 'DELETE').catch(() => undefined);
    }
    this.retainedDocument = null;
    if (this.photoUrl) URL.revokeObjectURL(this.photoUrl);
    this.photoUrl = '';
    this.extracted = '';
    this.fileName = '';
    this.warnings = [];
  }

  private async action(work: () => Promise<void>): Promise<void> {
    if (this.busy()) return;
    this.commands.busy.set(true);
    this.error.set('');
    try {
      await work();
    } catch (error) {
      this.error.set(errorText(error));
    } finally {
      this.commands.busy.set(false);
    }
  }
}
