import { Component, computed, input } from '@angular/core';
import { Summary } from '../../core/ledger.model';
import { money } from '../../core/formatting';
@Component({ selector: 'app-spending-charts', templateUrl: './spending-charts.html' })
export class SpendingCharts {
  readonly summary = input.required<Summary>();
  readonly peakDay = computed(() => Math.max(1, ...this.summary().days.map((day) => day.amount)));
  readonly money = money;
}
