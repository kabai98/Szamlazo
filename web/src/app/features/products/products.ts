import { Component, computed, inject, linkedSignal, signal } from '@angular/core';
import { FormsModule } from '@angular/forms';
import { LedgerData } from '../../core/ledger-data';
import { buildProductReport } from '../../core/product-report';
import { EditorCommands } from '../expenses/expense-editor/editor-commands';
import { ProductResults } from '../../shared/product-results/product-results';
@Component({ selector: 'app-products', imports: [FormsModule, ProductResults], templateUrl: './products.html' })
export class Products {
  readonly ledger = inject(LedgerData);
  readonly editor = inject(EditorCommands);
  readonly productQuery = signal('');
  readonly productMerchant = linkedSignal({
    source: () => this.ledger.month() + this.ledger.contextKey(),
    computation: () => '',
  });
  readonly productMerchants = computed(() =>
    [
      ...new Set(
        (this.ledger.summary()?.expenses ?? [])
          .filter((expense) => expense.items.length)
          .map((expense) => expense.merchant),
      ),
    ].sort((a, b) => a.localeCompare(b, 'hu')),
  );
  readonly productReport = computed(() =>
    buildProductReport(this.ledger.summary()?.expenses ?? [], this.productQuery(), this.productMerchant()),
  );
}
