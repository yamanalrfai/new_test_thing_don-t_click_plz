
import { Routes } from '@angular/router';

import {
  roleGuard,
  signedInGuard
} from './Core/Guards/auth-guard';

export const routes: Routes = [
  {
    path: '',
    redirectTo: 'login',
    pathMatch: 'full'
  },

  {
    path: 'login',
    loadComponent: () =>
      import('./Pages/Auth/login/login')
        .then(m => m.Login)
  },

  {
    path: 'change-password',
    canActivate: [signedInGuard],
    loadComponent: () =>
      import('./Pages/Auth/change-password/change-password')
        .then(m => m.ChangePassword)
  },

  {
    path: 'profile',
    canActivate: [roleGuard],
    data: { roles: ['Admin', 'SafetyManager', 'Driver'] },
    loadComponent: () =>
      import('./Layout/dashboard-layout/dashboard-layout')
        .then(m => m.DashboardLayout),
    children: [
      {
        path: '',
        loadComponent: () =>
          import('./Pages/Auth/profile/profile')
            .then(m => m.Profile)
      }
    ]
  },

  {
    path: 'contact',
    canActivate: [roleGuard],
    data: { roles: ['Admin', 'SafetyManager', 'Driver'] },
    loadComponent: () =>
      import('./Layout/dashboard-layout/dashboard-layout')
        .then(m => m.DashboardLayout),
    children: [
      {
        path: '',
        loadComponent: () =>
          import('./Pages/Support/contact-us/contact-us')
            .then(m => m.ContactUs)
      }
    ]
  },

  {
    path: 'admin',
    canActivate: [roleGuard],
    data: { roles: ['Admin'] },
    loadComponent: () =>
      import('./Layout/dashboard-layout/dashboard-layout')
        .then(m => m.DashboardLayout),
    children: [
      {
        path: '',
        redirectTo: 'dashboard',
        pathMatch: 'full'
      },
      {
        path: 'dashboard',
        loadComponent: () =>
          import('./Pages/Dashboard/dashboard-home/dashboard-home')
            .then(m => m.DashboardHome)
      }
    ]
  },

  {
    path: 'safety',
    canActivate: [roleGuard],
    data: { roles: ['SafetyManager'] },
    loadComponent: () =>
      import('./Layout/dashboard-layout/dashboard-layout')
        .then(m => m.DashboardLayout),
    children: [
      {
        path: '',
        redirectTo: 'dashboard',
        pathMatch: 'full'
      },
      {
        path: 'dashboard',
        loadComponent: () =>
          import('./Pages/Dashboard/dashboard-home/dashboard-home')
            .then(m => m.DashboardHome)
      }
    ]
  },

  {
    path: 'driver',
    canActivate: [roleGuard],
    data: { roles: ['Driver'] },
    loadComponent: () =>
      import('./Layout/dashboard-layout/dashboard-layout')
        .then(m => m.DashboardLayout),
    children: [
      {
        path: '',
        redirectTo: 'dashboard',
        pathMatch: 'full'
      },
      {
        path: 'dashboard',
        loadComponent: () =>
          import('./Pages/Dashboard/dashboard-home/dashboard-home')
            .then(m => m.DashboardHome)
      }
    ]
  },

  {
    path: '**',
    redirectTo: 'login'
  }
];
