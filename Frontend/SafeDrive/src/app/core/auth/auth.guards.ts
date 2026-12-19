
import { inject } from '@angular/core';
import { CanActivateFn, Router } from '@angular/router';
import { catchError, map, of } from 'rxjs';

import { AuthService } from './auth.service';
import type { SafeDriveRole } from './auth.models';

export const signedInGuard: CanActivateFn = () => {
  const auth = inject(AuthService);
  const router = inject(Router);

  if (!auth.isLoggedIn) {
    return router.parseUrl('/login');
  }

  return true;
};

export const roleGuard: CanActivateFn = (route) => {
  const auth = inject(AuthService);
  const router = inject(Router);

  const allowedRoles: SafeDriveRole[] =
    route.data['roles'] ?? [];

  if (!auth.isLoggedIn) {
    return router.parseUrl('/login');
  }

  return auth.ensureAccess().pipe(
    map((status) => {
      if (status === 'change-password') {
        return router.parseUrl('/change-password');
      }

      const currentRole = auth.user()?.role;

      if (currentRole && allowedRoles.includes(currentRole)) {
        return true;
      }

      return router.parseUrl(auth.homeUrl());
    }),

    catchError(() => of(router.parseUrl('/login')))
  );
};
