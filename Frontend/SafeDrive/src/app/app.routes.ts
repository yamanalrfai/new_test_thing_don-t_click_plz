import { Routes } from '@angular/router';

import {
  roleGuard,
  signedInGuard
} from './core/auth/auth.guards';

export const routes: Routes = [
  {
    path: '',
    redirectTo: 'login',
    pathMatch: 'full'
  },

  {
    path: 'login',
    loadComponent: () =>
      import('./features/auth/login/login')
        .then(m => m.Login)
  },

  {
    path: 'change-password',
    canActivate: [signedInGuard],
    loadComponent: () =>
      import('./features/auth/change-password/change-password')
        .then(m => m.ChangePassword)
  },

  {
    path: 'profile',
    canActivate: [roleGuard],
    data: {
      roles: ['Admin', 'SafetyManager', 'Driver']
    },
    loadComponent: () =>
      import('./layouts/dashboard-layout/dashboard-layout')
        .then(m => m.DashboardLayout),
    children: [
      {
        path: '',
        loadComponent: () =>
          import('./features/auth/profile/profile')
            .then(m => m.Profile)
      }
    ]
  },

  {
    path: 'admin',
    canActivate: [roleGuard],
    data: {
      roles: ['Admin']
    },
    loadComponent: () =>
      import('./layouts/dashboard-layout/dashboard-layout')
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
          import('./features/dashboard/dashboard-home/dashboard-home')
            .then(m => m.DashboardHome)
      }
    ]
  },

  {
    path: 'safety',
    canActivate: [roleGuard],
    data: {
      roles: ['SafetyManager']
    },
    loadComponent: () =>
      import('./layouts/dashboard-layout/dashboard-layout')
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
          import('./features/dashboard/dashboard-home/dashboard-home')
            .then(m => m.DashboardHome)
      }
    ]
  },

  {
    path: 'driver',
    canActivate: [roleGuard],
    data: {
      roles: ['Driver']
    },
    loadComponent: () =>
      import('./layouts/dashboard-layout/dashboard-layout')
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
          import('./features/dashboard/dashboard-home/dashboard-home')
            .then(m => m.DashboardHome)
      }
    ]
  },

{
  path: 'contact',
  canActivate: [roleGuard],
  data: {
    roles: ['Admin', 'SafetyManager', 'Driver']
  },
  loadComponent: () =>
    import('./layouts/dashboard-layout/dashboard-layout')
      .then(m => m.DashboardLayout),

  children: [
    {
      path: '',
      loadComponent: () =>
        import('./features/support/contact-us/contact-us')
          .then(m => m.ContactUs)
    }
  ]
},

  {
    path: '**',
    redirectTo: 'login'
  }
];