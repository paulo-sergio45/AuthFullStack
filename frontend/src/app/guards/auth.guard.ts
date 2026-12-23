import { inject } from '@angular/core';
import { CanActivateFn, Router } from '@angular/router';
import { map } from 'rxjs';
import { AuthService } from '../service/auth.service';

/** Só deixa passar quem está logado; os demais vão para o login. */
export const authGuard: CanActivateFn = (_route, state) => {
  const auth = inject(AuthService);
  const router = inject(Router);

  return auth
    .restoreSession()
    .pipe(
      map((ok) =>
        ok ? true : router.createUrlTree(['/login'], { queryParams: { returnUrl: state.url } }),
      ),
    );
};

/** Só deixa passar Admin. */
export const adminGuard: CanActivateFn = (_route, state) => {
  const auth = inject(AuthService);
  const router = inject(Router);

  return auth.restoreSession().pipe(
    map((ok) => {
      if (!ok) return router.createUrlTree(['/login'], { queryParams: { returnUrl: state.url } });
      return auth.isAdmin() ? true : router.createUrlTree(['/home']);
    }),
  );
};

/** Tela de login: quem já está logado vai direto para a home. */
export const guestGuard: CanActivateFn = () => {
  const auth = inject(AuthService);
  const router = inject(Router);

  return auth.restoreSession().pipe(map((ok) => (ok ? router.createUrlTree(['/home']) : true)));
};
