import { Component, computed, inject } from '@angular/core';
import { LedgerData } from '../../core/ledger-data';
import { money, weekdays } from '../../core/formatting';
import { SpendingCharts } from '../../shared/spending-charts/spending-charts';
@Component({ selector: 'app-analysis', imports: [SpendingCharts], templateUrl: './analysis.html' })
export class Analysis {
  readonly ledger = inject(LedgerData);
  readonly money = money;
  readonly weekdays = weekdays;
  readonly peakWeekday = computed(() =>
    Math.max(1, ...(this.ledger.summary()?.weekdays ?? []).map((day) => day.average)),
  );
  readonly highestWeekday = computed(() => {
    const highest = [...(this.ledger.summary()?.weekdays ?? [])].sort((a, b) => b.average - a.average)[0];
    return highest?.average ? weekdays[highest.index] : '—';
  });
}
