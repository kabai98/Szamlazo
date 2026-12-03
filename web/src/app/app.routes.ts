import { inject } from '@angular/core';
import { Routes } from '@angular/router';
import { authenticated, anonymous } from './core/auth-guards';
import { SessionData } from './core/session-data';
export const routes: Routes = [
  {
    path: 'login',
    canActivate: [anonymous],
    data: { mode: 'login' },
    title: 'Bejelentkezés · Számlázó',
    loadComponent: () => import('./features/auth/auth-page').then((m) => m.AuthPage),
  },
  {
    path: 'register',
    canActivate: [anonymous],
    data: { mode: 'register' },
    title: 'Regisztráció · Számlázó',
    loadComponent: () => import('./features/auth/auth-page').then((m) => m.AuthPage),
  },
  {
    path: '',
    canActivate: [authenticated],
    canActivateChild: [authenticated],
    loadComponent: () => import('./layout/workspace').then((m) => m.Workspace),
    children: [
      {
        path: 'households/join',
        title: 'Meghívás elfogadása · Számlázó',
        loadComponent: () => import('./features/households/join-household').then((m) => m.JoinHousehold),
      },
      {
        path: 'households',
        title: 'Háztartások · Számlázó',
        loadComponent: () => import('./features/households/households').then((m) => m.Households),
      },
      {
        path: 'households/:id',
        title: 'Háztartás kezelése · Számlázó',
        loadComponent: () => import('./features/households/households').then((m) => m.Households),
      },
      { path: '', pathMatch: 'full', redirectTo: () => inject(SessionData).settings()?.startPage ?? 'overview' },
      {
        path: 'overview',
        title: 'Áttekintés · Számlázó',
        loadComponent: () => import('./features/overview/overview').then((m) => m.Overview),
      },
      {
        path: 'expenses',
        title: 'Kiadások · Számlázó',
        loadComponent: () => import('./features/expenses/expenses').then((m) => m.Expenses),
      },
      {
        path: 'analysis',
        title: 'Elemzés · Számlázó',
        loadComponent: () => import('./features/analysis/analysis').then((m) => m.Analysis),
      },
      {
        path: 'products',
        title: 'Termékek · Számlázó',
        loadComponent: () => import('./features/products/products').then((m) => m.Products),
      },
      {
        path: 'settings',
        title: 'Beállítások · Számlázó',
        loadComponent: () => import('./features/settings/settings').then((m) => m.Settings),
      },
    ],
  },
  { path: '**', redirectTo: '' },
];
