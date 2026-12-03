import { Component, input, output } from '@angular/core';
import { Expense, ProductReport } from '../../core/ledger.model';
import { money, shortDate } from '../../core/formatting';
@Component({ selector: 'app-product-results', templateUrl: './product-results.html' })
export class ProductResults {
  readonly report = input.required<ProductReport>();
  readonly selected = output<Expense>();
  readonly money = money;
  readonly shortDate = shortDate;
}
