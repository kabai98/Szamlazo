import { Expense, ProductLine, ProductReport } from './ledger.model';
export function buildProductReport(expenses: Expense[], query: string, merchant = ''): ProductReport {
  const words = productWords(query);
  const rows: ProductLine[] = [];
  const stores = new Map<string, number>();
  let total = 0;
  for (const expense of expenses) {
    if (merchant && merchant !== expense.merchant) continue;
    for (const item of expense.items) {
      const itemWords = productWords(item.name);
      if (!words.every((word) => itemWords.includes(word))) continue;
      const amount = Math.round((item.amount ?? 0) * 100);
      rows.push({ item, expense });
      total += amount;
      stores.set(expense.merchant, (stores.get(expense.merchant) ?? 0) + amount);
    }
  }
  return {
    rows,
    total: total / 100,
    stores: [...stores]
      .map(([name, amount]) => ({ name, amount: amount / 100 }))
      .sort((left, right) => right.amount - left.amount),
  };
}

export function productWords(value: string): string[] {
  return (
    value
      .toLocaleLowerCase('hu')
      .normalize('NFD')
      .replace(/\p{M}/gu, '')
      .match(/[\p{L}\p{N}]+/gu) ?? []
  );
}
