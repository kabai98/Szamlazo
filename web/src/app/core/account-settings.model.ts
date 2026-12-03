export interface AccountSettings {
  defaultCategory: string;
  startPage: 'overview' | 'expenses';
}

export const DEFAULT_ACCOUNT_SETTINGS: AccountSettings = { defaultCategory: 'Egyéb', startPage: 'overview' };
