export type Source = 'manual' | 'pdf' | 'image' | 'spreadsheet';
export type Dialog = 'expense' | 'import' | 'budget';
export interface Item {
  name: string;
  amount: number | null;
  quantity?: number;
  unit?: string;
  unitPrice?: number;
  kind?: 'product' | 'discount';
}
export interface Expense {
  id: string;
  merchant: string;
  date: string;
  amount: number | null;
  category: string;
  source: Source;
  items: Item[];
  paymentMethod?: string;
  transactionTime?: string;
  householdId?: string;
  recordedBy?: string;
  canEdit?: boolean;
  storedDocumentId?: string;
}
export interface ProductLine {
  item: Item;
  expense: Expense;
}
export interface ProductReport {
  rows: ProductLine[];
  total: number;
  stores: { name: string; amount: number }[];
}
export interface Summary {
  budget: number | null;
  total: number;
  previous: number;
  expenses: Expense[];
  days: { day: number; amount: number }[];
  weekdays: { index: number; average: number }[];
  categories: { name: string; amount: number }[];
}
