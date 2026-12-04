import { TestBed } from '@angular/core/testing';
import { signal } from '@angular/core';
import { afterEach, beforeEach, describe, expect, it, vi } from 'vitest';
import { ExpenseEditor } from './expense-editor';
import { EditorCommands } from './editor-commands';
import { ApiClient } from '../../../core/api-client';
import { LedgerData } from '../../../core/ledger-data';
import { SessionData } from '../../../core/session-data';
import { Expense } from '../../../core/ledger.model';

describe('Expense editing and import review', () => {
  const request = vi.fn();
  const refresh = vi.fn();
  const row: Expense = {
    id: 'existing-expense',
    merchant: 'Tesztbolt',
    date: '2026-12-01',
    amount: 900,
    category: 'Egyéb',
    source: 'manual',
    items: [{ name: 'Kenyér', amount: 1000 }],
  };

  beforeEach(() => {
    request.mockReset().mockResolvedValue(undefined);
    refresh.mockReset().mockResolvedValue(undefined);
    TestBed.configureTestingModule({
      providers: [
        EditorCommands,
        { provide: ApiClient, useValue: { request } },
        {
          provide: LedgerData,
          useValue: {
            month: signal('2026-12'),
            monthLabel: signal('2026. december'),
            summary: signal({ budget: 10000 }),
            message: signal(''),
            households: { choices: signal([]), selected: signal(null), select: vi.fn() },
            apiPath: (path: string, id: string | null) => (id ? '/households/' + id + path : path),
            refresh,
          },
        },
        {
          provide: SessionData,
          useValue: {
            email: signal('editor@example.test'),
            categories: signal(['Egyéb', 'Élelmiszer']),
            settings: signal({ defaultCategory: 'Élelmiszer' }),
          },
        },
      ],
    });
    // jsdom does not implement native modal methods; model their observable open state.
    Object.defineProperty(HTMLDialogElement.prototype, 'showModal', {
      configurable: true,
      value: function (this: HTMLDialogElement) {
        this.open = true;
      },
    });
    Object.defineProperty(HTMLDialogElement.prototype, 'close', {
      configurable: true,
      value: function (this: HTMLDialogElement) {
        this.open = false;
      },
    });
  });

  afterEach(() => {
    Reflect.deleteProperty(HTMLDialogElement.prototype, 'showModal');
    Reflect.deleteProperty(HTMLDialogElement.prototype, 'close');
  });

  it('opens a fresh draft with the account category through the shared command', async () => {
    const fixture = TestBed.createComponent(ExpenseEditor);
    await fixture.whenStable();
    TestBed.inject(EditorCommands).open('expense');
    await fixture.whenStable();
    expect(fixture.nativeElement.querySelector('dialog').open).toBe(true);
    expect(fixture.nativeElement.querySelector('input[placeholder="Például SPAR"]')).toBeTruthy();
    expect(fixture.componentInstance.rows[0].category).toBe('Élelmiszer');
    expect(fixture.componentInstance.rows[0].date.startsWith('2026-12')).toBe(true);
  });

  it('rejects a negative product but allows an explicit negative discount', async () => {
    const fixture = TestBed.createComponent(ExpenseEditor);
    await fixture.whenStable();
    const editor = fixture.componentInstance;
    editor.open('expense', row);
    editor.rows[0].items.push({ name: 'Kedvezmény', amount: -100, kind: 'product' });
    await editor.save();
    expect(editor.error()).toContain('A termék ára legalább 0 Ft');
    expect(request).not.toHaveBeenCalled();
    editor.rows[0].items[1].kind = 'discount';
    await editor.save();
    expect(request).toHaveBeenCalledWith('/expenses/existing-expense', 'PUT', editor.rows[0]);
    expect(refresh).toHaveBeenCalledOnce();
    expect(editor.editor().nativeElement.open).toBe(false);
    expect(row.items).toHaveLength(1);
  });

  it('keeps an imported preview editable until the user explicitly saves', async () => {
    request.mockResolvedValueOnce({
      rows: [{ ...row, source: 'image' }],
      warnings: ['Ellenőrizd a nevet.'],
      text: 'Teszt OCR',
    });
    const fixture = TestBed.createComponent(ExpenseEditor);
    await fixture.whenStable();
    const editor = fixture.componentInstance;
    editor.open('import');
    await fixture.whenStable();
    const input: HTMLInputElement = fixture.nativeElement.querySelector('input[type="file"]');
    Object.defineProperty(input, 'files', { value: [new File(['test'], 'receipt.tif', { type: 'image/tiff' })] });
    input.dispatchEvent(new Event('change'));
    await fixture.whenStable();
    expect(request).toHaveBeenCalledTimes(1);
    expect(request.mock.calls[0][0]).toBe('/import');
    expect(editor.extracted).toBe('Teszt OCR');
    expect(editor.warnings).toEqual(['Ellenőrizd a nevet.']);
    expect(fixture.nativeElement.textContent).toContain('Ellenőrizd az adatokat mentés előtt');
    editor.rows[0].merchant = 'Javított bolt';
    await editor.save();
    expect(request).toHaveBeenLastCalledWith('/expenses', 'POST', editor.rows);
    expect(editor.rows[0].merchant).toBe('Javított bolt');
    expect(refresh).toHaveBeenCalledOnce();
  });

  it('never sends a mutation for a shared expense marked read-only', async () => {
    const fixture = TestBed.createComponent(ExpenseEditor);
    await fixture.whenStable();
    fixture.componentInstance.open('expense', { ...row, canEdit: false, householdId: 'household-one' });
    await fixture.componentInstance.save();
    expect(request).not.toHaveBeenCalled();
  });

  it('propagates the retained original identifier and discards an abandoned preview', async () => {
    const document = { id: '0da34375-a313-48be-9db1-ee0f72556951', filename: 'receipt.tif', sizeBytes: 100 };
    request.mockResolvedValueOnce({ rows: [{ ...row, source: 'image' }], warnings: [], text: '', document });
    const fixture = TestBed.createComponent(ExpenseEditor);
    await fixture.whenStable();
    const editor = fixture.componentInstance;
    editor.open('import');
    await fixture.whenStable();
    const input: HTMLInputElement = fixture.nativeElement.querySelector('input[type="file"]');
    Object.defineProperty(input, 'files', { value: [new File(['test'], 'receipt.tif', { type: 'image/tiff' })] });
    input.dispatchEvent(new Event('change'));
    await fixture.whenStable();
    expect(editor.rows[0].storedDocumentId).toBe(document.id);
    expect(fixture.nativeElement.textContent).toContain('Az eredeti fájlt a kiadással együtt megőrizzük.');
    editor.resetEditor();
    expect(request).toHaveBeenLastCalledWith('/import/' + document.id + '/original', 'DELETE');
  });

  it('keeps the original household as the save destination', async () => {
    const fixture = TestBed.createComponent(ExpenseEditor);
    await fixture.whenStable();
    fixture.componentInstance.open('expense', { ...row, householdId: 'household-one' });
    await fixture.componentInstance.save();
    expect(request.mock.calls[0][0]).toBe('/households/household-one/expenses/existing-expense');
  });
});
