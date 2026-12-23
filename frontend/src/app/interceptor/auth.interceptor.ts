import { HttpErrorResponse, HttpInterceptorFn, HttpRequest } from '@angular/common/http';
import { inject } from '@angular/core';
import { Router } from '@angular/router';
import { catchError, switchMap, throwError } from 'rxjs';
import { environment } from '../../environments/environment';
import { AuthService } from '../service/auth.service';

/** Requisições que levam o access token no header Authorization. */
function needsBearer(url: string): boolean {
  return (
    url.startsWith(`${environment.apiUrl}/v1/`) ||
    url === `${environment.apiUrl}${environment.apiPathToken}/logout-all`
  );
}

function withBearer(req: HttpRequest<unknown>, token: string | null) {
  return token ? req.clone({ setHeaders: { Authorization: `Bearer ${token}` } }) : req;
}

/**
 * Coloca o Bearer nas chamadas da API e, se a resposta for 401 (access token expirado),
 * renova o token pelo cookie e repete a requisição uma vez.
 */
export const authInterceptor: HttpInterceptorFn = (req, next) => {
  if (!needsBearer(req.url)) return next(req);

  const auth = inject(AuthService);
  const router = inject(Router);

  return next(withBearer(req, auth.getAccessToken())).pipe(
    catchError((err) => {
      if (!(err instanceof HttpErrorResponse) || err.status !== 401) {
        return throwError(() => err);
      }

      return auth.refresh().pipe(
        switchMap((token) => {
          if (!token) {
            auth.endSession(router.url);
            return throwError(() => err);
          }
          return next(withBearer(req, token));
        }),
      );
    }),
  );
};
