import { Routes } from '@angular/router';
import { Login } from './login/login';

export const authRoutes: Routes = [
  {
    path: '',
    pathMatch: 'full',
    redirectTo: 'login',
  },

  {
    path: 'login',
    component: Login,
    title: 'Login',
  },
];
