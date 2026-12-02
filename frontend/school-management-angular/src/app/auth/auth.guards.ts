import { CanActivateFn, Router } from '@angular/router';
import { inject } from '@angular/core';
import { AuthenticationService } from './authentication.service';
import { UserRole } from './authentication.models';

export const authenticationGuard: CanActivateFn = (_route, state) => {
  const authentication = inject(AuthenticationService);
  const router = inject(Router);
  return authentication.isAuthenticated()
    ? true
    : router.createUrlTree(['/login'], { queryParams: { returnUrl: state.url } });
};

export const roleGuard: CanActivateFn = (route) => {
  const authentication = inject(AuthenticationService);
  const router = inject(Router);
  const roles = route.data['roles'] as UserRole[] | undefined;
  return roles && authentication.hasAnyRole(roles)
    ? true
    : router.createUrlTree(['/access-denied']);
};
