
import { inject } from '@angular/core';
import { CanActivateFn, Router } from '@angular/router';
import { catchError, map, of } from 'rxjs';

import { AuthService } from '../Services/auth';
import { SafeDriveRole } from '../../Models/auth.models';

export const signedInGuard: CanActivateFn = () => {
  const authService = inject(AuthService);
  const router = inject(Router);

  if (!authService.isLoggedIn()) {
    return router.createUrlTree(['/login']);
  }

  return true;
};

export const roleGuard: CanActivateFn = route => {
  const authService = inject(AuthService);
  const router = inject(Router);

  if (!authService.isLoggedIn()) {
    return router.createUrlTree(['/login']);
  }

  const allowedRoles =
    route.data['roles'] as SafeDriveRole[] ?? [];

  return authService.ensureAccess().pipe(
    map(status => {
      if (status === 'change-password') {
        return router.createUrlTree(['/change-password']);
      }

      const role = authService.role();

      if (role && allowedRoles.includes(role)) {
        return true;
      }

      return router.createUrlTree([authService.homeUrl()]);
    }),

    catchError(() =>
      of(router.createUrlTree(['/login']))
    )
  );
};
