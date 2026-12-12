import { inject } from '@angular/core';
import { CanActivateFn, Router } from '@angular/router';
import { Role } from '../models/auth.models';
import { AuthService } from './auth.service';

const homeOf = (role: Role) => (role === 'Analyst' ? '/review' : '/overview');

/** Guards only decide what to show. The API enforces every permission itself. */
export const requireRole =
  (role: Role): CanActivateFn =>
  () => {
    const auth = inject(AuthService);
    const router = inject(Router);
    const user = auth.user();

    if (!user || !auth.isSignedIn()) return router.parseUrl('/login');
    return user.role === role || router.parseUrl(homeOf(user.role));
  };

export const homeRedirect: CanActivateFn = () => {
  const auth = inject(AuthService);
  const user = auth.user();
  return inject(Router).parseUrl(user && auth.isSignedIn() ? homeOf(user.role) : '/login');
};

export const signedOutOnly: CanActivateFn = () =>
  inject(AuthService).isSignedIn() ? inject(Router).parseUrl('/') : true;
