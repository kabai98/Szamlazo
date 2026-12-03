import { Component, input, output } from '@angular/core';
import { Expense } from '../../core/ledger.model';
import { money, shortDate, sources } from '../../core/formatting';
@Component({ selector: 'app-expense-table', templateUrl: './expense-table.html' })
export class ExpenseTable {
  readonly expenses = input.required<Expense[]>();
  readonly selected = output<Expense>();
  readonly money = money;
  readonly shortDate = shortDate;
  readonly sources = sources;
}
