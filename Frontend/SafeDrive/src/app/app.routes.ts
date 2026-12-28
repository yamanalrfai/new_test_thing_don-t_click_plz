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

  // =========================================
  // AUTHENTICATION
  // =========================================

  {
    path: 'login',
    loadComponent: () =>
      import('./Pages/Auth/login/login')
        .then(m => m.Login)
  },
  {
  path: 'forgot-password',
  loadComponent: () =>
    import('./Pages/Auth/forgot-password/forgot-password')
      .then(m => m.ForgotPassword)
},
{
  path: 'reset-password',
  loadComponent: () =>
    import('./Pages/Auth/reset-password/reset-password')
      .then(m => m.ResetPassword)
},
  {
    path: 'change-password',
    canActivate: [signedInGuard],
    loadComponent: () =>
      import('./Pages/Auth/change-password/change-password')
        .then(m => m.ChangePassword)
  },

  // =========================================
  // SHARED PAGES
  // =========================================

  {
    path: 'profile',
    canActivate: [roleGuard],
    data: {
      roles: ['Admin', 'SafetyManager', 'Driver']
    },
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
    data: {
      roles: ['Admin', 'SafetyManager', 'Driver']
    },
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
  path: 'notifications',
  canActivate: [roleGuard],
  data: {
    roles: ['Admin', 'SafetyManager', 'Driver']
  },
  loadComponent: () =>
    import('./Layout/dashboard-layout/dashboard-layout')
      .then(m => m.DashboardLayout),
  children: [
    {
      path: '',
      loadComponent: () =>
        import('./features/notifications/notification-list/notification-list')
          .then(m => m.NotificationList)
    }
  ]
},

  // =========================================
  // ADMIN ROUTES
  // =========================================

  {
    path: 'admin',
    canActivate: [roleGuard],
    data: {
      roles: ['Admin']
    },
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

      // Users Management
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
        path: 'vehicles',
        loadComponent: () =>
          import('./Pages/Admin/Vehicles/vehicles-list/vehicles-list')
            .then(m => m.VehiclesList)
      },

      {
        path: 'score-rules',
        loadComponent: () =>
          import('./Pages/Admin/ScoreRules/score-rules-management/score-rules-management')
            .then(m => m.ScoreRulesManagement)
      },

      // Reports & Analytics
      {
        path: 'reports',
        loadComponent: () =>
          import('./Pages/Reports/driver-reports/driver-reports')
            .then(m => m.DriverReports)
      },

      {
        path: 'audit-log',
        loadComponent: () =>
          import('./features/audit-log/audit-log-list/audit-log-list')
            .then(m => m.AuditLogList)
      },

      // Coaching Management
      {
        path: 'coaching',
        loadComponent: () =>
          import('./Pages/Coaching/coaching-management/coaching-management')
            .then(m => m.CoachingManagement)
      },

      // Disputes Management
      {
        path: 'disputes',
        loadComponent: () =>
          import('./Pages/Disputes/dispute-list/dispute-list')
            .then(m => m.DisputeList)
      },

      // Driving Events - Placeholder
     {
  path: 'events',
  loadComponent: () =>
    import('./Pages/DrivingEvents/driving-events/driving-events')
      .then(m => m.DrivingEvents)
},

      // Trips Management
      {
        path: 'trips',
        loadComponent: () =>
          import('./Pages/Trips/trips-management/trips-management')
            .then(m => m.TripsManagement)
      },
      // Live Monitoring - Admin
      {
        path: 'live-monitoring',
        loadComponent: () =>
          import('./Pages/Monitoring/live-monitoring/live-monitoring')
            .then(m => m.LiveMonitoring)
      },
      // FR-14 Trip Details
      {
        path: 'trips/:id',
        loadComponent: () =>
          import('./Pages/Trips/trip-details/trip-details')
            .then(m => m.TripDetails)
      },

      // FR-09 Drivers Monitoring
      {
        path: 'drivers',
        loadComponent: () =>
          import('./Pages/Drivers/drivers-monitoring/drivers-monitoring')
            .then(m => m.DriversMonitoring)
      },

      // FR-09 Driver Details (score and history)
      {
        path: 'drivers/:id',
        loadComponent: () =>
          import('./Pages/Drivers/driver-details/driver-details')
            .then(m => m.DriverDetails)
      }

    ]
  },

  // =========================================
  // SAFETY MANAGER ROUTES
  // =========================================

  {
    path: 'safety',
    canActivate: [roleGuard],
    data: {
      roles: ['SafetyManager']
    },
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
    import('./features/dashboard/manager-dashboard/manager-dashboard')
      .then(m => m.ManagerDashboard)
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
      {
  path: 'events',
  loadComponent: () =>
    import('./Pages/DrivingEvents/driving-events/driving-events')
      .then(m => m.DrivingEvents)
},

      // Reports & Analytics
      {
        path: 'reports',
        loadComponent: () =>
          import('./Pages/Reports/driver-reports/driver-reports')
            .then(m => m.DriverReports)
      },

      // Event Review - Placeholder
     {
  path: 'event-review',
  loadComponent: () =>
    import('./features/event-review/event-review-list/event-review-list')
      .then(m => m.EventReviewList)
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
      },
      // FR-14 Trip Details
      {
        path: 'trips/:id',
        loadComponent: () =>
          import('./Pages/Trips/trip-details/trip-details')
            .then(m => m.TripDetails)
      },

      // FR-09 Drivers Monitoring
      {
        path: 'drivers',
        loadComponent: () =>
          import('./Pages/Drivers/drivers-monitoring/drivers-monitoring')
            .then(m => m.DriversMonitoring)
      },

      // FR-09 Driver Details (score and history)
      {
        path: 'drivers/:id',
        loadComponent: () =>
          import('./Pages/Drivers/driver-details/driver-details')
            .then(m => m.DriverDetails)
      },
      {
  path: 'leaderboard',
  loadComponent: () =>
    import('./features/leaderboard/leaderboard/leaderboard')
      .then(m => m.Leaderboard)
}
    ]
  },

  // =========================================
  // DRIVER ROUTES
  // =========================================

  {
    path: 'driver',
    canActivate: [roleGuard],
    data: {
      roles: ['Driver']
    },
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
          import('./Pages/Dashboard/driver-dashboard/driver-dashboard')
            .then(m => m.DriverDashboard)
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

      // My Trips
      {
        path: 'trips',
        loadComponent: () =>
          import('./Pages/Trips/my-trips/my-trips')
            .then(m => m.MyTrips)
      },

      // FR-14 Trip Details
      {
        path: 'trips/:id',
        loadComponent: () =>
          import('./Pages/Trips/trip-details/trip-details')
            .then(m => m.TripDetails)
      },
      // FR-10 / FR-12 Start and End Trip (Driver)
      {
        path: 'start-trip',
        loadComponent: () =>
          import('./Pages/Trips/start-end-trip/start-end-trip')
            .then(m => m.StartEndTrip)
      },
      {
        path: 'score',
        loadComponent: () =>
          import('./Pages/Drivers/score-performance/score-performance')
            .then(m => m.ScorePerformance)
      },
      {
        path: 'my-badges',
        loadComponent: () =>
          import('./Pages/Driver/my-badges/my-badges')
            .then(m => m.MyBadges)
      },
      {
        path: 'leaderboard',
        loadComponent: () =>
          import('./features/leaderboard/leaderboard/leaderboard')
            .then(m => m.Leaderboard)
      }

    ]
  },

  // =========================================
  // FALLBACK ROUTE
  // =========================================
{
  path: 'badges',
  redirectTo: 'driver/my-badges',
  pathMatch: 'full'
},
  {
    path: '**',
    redirectTo: 'login'
  }

];