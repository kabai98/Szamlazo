import { describe, expect, it } from 'vitest';
import { buildProductReport } from './product-report';
import { Expense } from './ledger.model';

const expenses: Expense[] = [
  {
    id: 'one',
    merchant: 'SPAR',
    date: '2026-12-01',
    amount: 1500,
    category: 'Egyéb',
    source: 'manual',
    items: [
      { name: 'TEJ 2,8%', amount: 359 },
      { name: 'TEJFÖL', amount: 400 },
      { name: 'Tej kedvezmény', amount: -50, kind: 'discount' },
    ],
  },
  {
    id: 'two',
    merchant: 'PENNY',
    date: '2026-12-02',
    amount: 500,
    category: 'Egyéb',
    source: 'manual',
    items: [{ name: 'Tej', amount: 299 }],
  },
];

describe('Product reports', () => {
  it('matches whole words, retains discounts and sums item prices rather than receipt totals', () => {
    const result = buildProductReport(expenses, 'tej');
    expect(result.rows.map((line) => line.item.name)).toEqual(['TEJ 2,8%', 'Tej kedvezmény', 'Tej']);
    expect(result.total).toBe(608);
    expect(result.stores).toEqual([
      { name: 'SPAR', amount: 309 },
      { name: 'PENNY', amount: 299 },
    ]);
  });
  it('limits the report to the selected merchant', () => {
    expect(buildProductReport(expenses, 'TEJ', 'PENNY').total).toBe(299);
  });
});
