export interface AccountSettings {
  defaultCategory: string;
  startPage: 'overview' | 'expenses';
  keepOriginalFiles?: boolean;
}

export const DEFAULT_ACCOUNT_SETTINGS: AccountSettings = {
  defaultCategory: 'Egyéb',
  startPage: 'overview',
  keepOriginalFiles: false,
};
