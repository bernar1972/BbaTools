import { Routes } from '@angular/router';

export const routes: Routes = [
  {
    path: '',
    loadChildren: () =>
      import('./features/diagnostics/diagnostics.routes').then((m) => m.DIAGNOSTICS_ROUTES),
  },
];
