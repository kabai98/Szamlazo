const numberFormat = new Intl.NumberFormat('hu-HU', { maximumFractionDigits: 2 });
export const money = (value: number | null | undefined): string =>
  value == null ? '—' : numberFormat.format(value) + ' Ft';
export const shortDate = (value: string): string => value.replaceAll('-', '.') + '.';
export const today = (): string => new Intl.DateTimeFormat('sv-SE', { timeZone: 'Europe/Budapest' }).format(new Date());
export const sources = { manual: 'Kézi', pdf: 'PDF', image: 'Fotó', spreadsheet: 'Táblázat' };
export const weekdays = ['Hétfő', 'Kedd', 'Szerda', 'Csütörtök', 'Péntek', 'Szombat', 'Vasárnap'];
