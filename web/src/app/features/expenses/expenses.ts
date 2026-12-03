import { Component, computed, inject, signal } from '@angular/core';
import { FormsModule } from '@angular/forms';
import { LedgerData } from '../../core/ledger-data';
import { buildProductReport, productWords } from '../../core/product-report';
import { EditorCommands } from './expense-editor/editor-commands';
import { ExpenseTable } from '../../shared/expense-table/expense-table';
import { ProductResults } from '../../shared/product-results/product-results';
@Component({
  selector: 'app-expenses',
  imports: [FormsModule, ExpenseTable, ProductResults],
  templateUrl: './expenses.html',
})
export class Expenses {
  readonly ledger = inject(LedgerData);
  readonly editor = inject(EditorCommands);
  readonly query = signal('');
  readonly productMatches = computed(() => {
    if (!productWords(this.query()).length) return null;
    const report = buildProductReport(this.ledger.summary()?.expenses ?? [], this.query());
    return report.rows.length ? report : null;
  });
  readonly shownExpenses = computed(() => {
    const query = this.query().trim().toLocaleLowerCase('hu');
    const expenses = this.ledger.summary()?.expenses ?? [];
    return query
      ? expenses.filter((row) =>
          [row.merchant, row.category].some((value) => value.toLocaleLowerCase('hu').includes(query)),
        )
      : expenses;
  });
}
