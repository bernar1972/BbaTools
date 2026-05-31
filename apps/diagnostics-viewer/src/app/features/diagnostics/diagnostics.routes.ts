import { Routes } from '@angular/router';

export const DIAGNOSTICS_ROUTES: Routes = [
  {
    path: '',
    loadComponent: () =>
      import('./pages/diagnostics-page/diagnostics-page').then((m) => m.DiagnosticsPage),
  },
];

