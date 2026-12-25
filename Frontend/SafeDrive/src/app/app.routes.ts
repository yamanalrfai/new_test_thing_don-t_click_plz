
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
          import('./Pages/Dashboard/admin-dashboard/admin-dashboard')
            .then(m => m.AdminDashboard)
      },
      {
        path: 'users',
        loadComponent: () =>
          import('./Pages/Admin/Users/users-list/users-list')
            .then(m => m.UsersList)
      },
      {
        path: 'users/create',
        loadComponent: () =>
          import('./Pages/Admin/Users/user-create/user-create')
            .then(m => m.UserCreate)
      },
      {
        path: 'users/:id',
        loadComponent: () =>
          import('./Pages/Admin/Users/user-details/user-details')
            .then(m => m.UserDetails)
      },
      {
        path: 'users/:id/edit',
        loadComponent: () =>
          import('./Pages/Admin/Users/user-edit/user-edit')
            .then(m => m.UserEdit)
      },
      {
        path: 'coaching',
        loadComponent: () =>
          import('./Pages/Coaching/coaching-management/coaching-management')
            .then(m => m.CoachingManagement)
      },
      {
        path: 'disputes',
        loadComponent: () =>
          import('./Pages/Disputes/dispute-list/dispute-list')
            .then(m => m.DisputeList)
      },
      // Placeholder for Doha's Event Review component
      {
        path: 'events',
        loadComponent: () =>
          import('./Pages/Disputes/event-review-placeholder/event-review-placeholder')
            .then(m => m.EventReviewPlaceholder)
      },
      // FR-13 Trips Management (Admin)
      {
        path: 'trips',
        loadComponent: () =>
          import('./Pages/Trips/trips-management/trips-management')
            .then(m => m.TripsManagement)
      },
      {
  path: 'live-monitoring',
  loadComponent: () =>
    import('./Pages/Monitoring/live-monitoring/live-monitoring')
      .then(m => m.LiveMonitoring)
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
      },
      {
        path: 'coaching',
        loadComponent: () =>
          import('./Pages/Coaching/coaching-management/coaching-management')
            .then(m => m.CoachingManagement)
      },
      {
        path: 'disputes',
        loadComponent: () =>
          import('./Pages/Disputes/dispute-list/dispute-list')
            .then(m => m.DisputeList)
      },
      // Placeholder for Doha's Event Review component
      {
        path: 'event-review',
        loadComponent: () =>
          import('./Pages/Disputes/event-review-placeholder/event-review-placeholder')
            .then(m => m.EventReviewPlaceholder)
      },

      //Live Monitoring (Safety Manager)
      {
  path: 'live-monitoring',
  loadComponent: () =>
    import('./Pages/Monitoring/live-monitoring/live-monitoring')
      .then(m => m.LiveMonitoring)
},
      // FR-13 Trips Management (Safety Manager)
      {
        path: 'trips',
        loadComponent: () =>
          import('./Pages/Trips/trips-management/trips-management')
            .then(m => m.TripsManagement)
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
      },
      {
        path: 'coaching',
        loadComponent: () =>
          import('./Pages/Coaching/my-coaching/my-coaching')
            .then(m => m.MyCoaching)
      },
      {
        path: 'disputes',
        loadComponent: () =>
          import('./Pages/Disputes/driver-disputes/driver-disputes')
            .then(m => m.DriverDisputes)
      },
      // My Trips (Driver)
      {
        path: 'trips',
        loadComponent: () =>
          import('./Pages/Trips/my-trips/my-trips')
            .then(m => m.MyTrips)
      }
    ]
  },

  {
    path: '**',
    redirectTo: 'login'
  }
];
