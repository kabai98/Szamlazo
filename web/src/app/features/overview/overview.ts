import { Component, computed, inject } from '@angular/core';
import { RouterLink } from '@angular/router';
import { LedgerData } from '../../core/ledger-data';
import { EditorCommands } from '../expenses/expense-editor/editor-commands';
import { money } from '../../core/formatting';
import { ExpenseTable } from '../../shared/expense-table/expense-table';
import { SpendingCharts } from '../../shared/spending-charts/spending-charts';
@Component({
  selector: 'app-overview',
  imports: [RouterLink, ExpenseTable, SpendingCharts],
  templateUrl: './overview.html',
})
export class Overview {
  readonly ledger = inject(LedgerData);
  readonly editor = inject(EditorCommands);
  readonly money = money;
  readonly recentExpenses = computed(() => this.ledger.summary()?.expenses.slice(0, 5) ?? []);
  readonly budgetRemaining = computed(() => {
    const data = this.ledger.summary();
    return data?.budget == null ? null : data.budget - data.total;
  });
  readonly budgetRemainingAbsolute = computed(() => {
    const remaining = this.budgetRemaining();
    return remaining == null ? null : Math.abs(remaining);
  });
  readonly budgetProgress = computed(() => {
    const data = this.ledger.summary();
    return data?.budget ? Math.min(100, (data.total * 100) / data.budget) : 0;
  });
  readonly changeLabel = computed(() => {
    const data = this.ledger.summary();
    if (!data || data.previous <= 0) return 'Az előző hónapból nincs kiadás';
    const percent = (data.total / data.previous - 1) * 100;
    return (
      (percent > 0 ? '+' : '') +
      new Intl.NumberFormat('hu-HU', { maximumFractionDigits: 1 }).format(percent) +
      '% az előző hónaphoz képest'
    );
  });
}
