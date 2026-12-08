import { Routes } from '@angular/router';
import { authGuard } from './core/auth/auth.guard';
import { guestGuard } from './core/auth/guest.guard';
import { authRoutes } from './features/auth/auth.routes';
import { Dashboard } from './features/dashboard/dashboard';
import { AuthLayout } from './layouts/auth-layout/auth-layout';
import { MainLayout } from './layouts/main-layout/main-layout';

export const routes: Routes = [
  // Public area: only reachable when NOT authenticated
  {
    path: 'auth',
    component: AuthLayout,
    canActivateChild: [guestGuard],
    children: authRoutes,
  },

  // Private area: only reachable when authenticated
  {
    path: '',
    component: MainLayout,
    canActivateChild: [authGuard],
    children: [
      {
        path: '',
        pathMatch: 'full',
        redirectTo: 'dashboard',
      },
      {
        path: 'dashboard',
        component: Dashboard,
        title: 'Dashboard',
      },
    ],
  },

  {
    path: '**',
    redirectTo: '',
  },
];
