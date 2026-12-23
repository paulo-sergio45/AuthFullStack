import { HttpClient, HttpErrorResponse, HttpParams } from '@angular/common/http';
import { computed, inject, Injectable, PLATFORM_ID, signal } from '@angular/core';
import { isPlatformBrowser } from '@angular/common';
import { Router } from '@angular/router';
import {
  catchError,
  finalize,
  map,
  Observable,
  of,
  retry,
  shareReplay,
  switchMap,
  tap,
  throwError,
  timer,
} from 'rxjs';
import { environment } from '../../environments/environment';
import { TokenResponse } from '../model/Token';
import { User } from '../model/User';

/**
 * Sessão do usuário.
 *
 * - access token (JWT, curto): fica só na memória (signal). Some ao recarregar a página.
 * - refresh token: fica num cookie httpOnly que o JavaScript não lê; o navegador envia
 *   sozinho para /token/* (por isso `withCredentials: true` nessas chamadas).
 *
 * Ao abrir o app (ou recarregar), `restoreSession()` chama /token/refresh para obter
 * um novo access token a partir do cookie.
 */
@Injectable({ providedIn: 'root' })
export class AuthService {
  private readonly http = inject(HttpClient);
  private readonly router = inject(Router);
  private readonly isBrowser = isPlatformBrowser(inject(PLATFORM_ID));

  private readonly tokenUrl = environment.apiUrl + environment.apiPathToken;
  private readonly authUrl = environment.apiUrl + environment.apiPathAuth;

  private readonly accessToken = signal<string | null>(null);
  private readonly user = signal<User | null>(null);

  readonly currentUser = this.user.asReadonly();
  readonly isAuthenticated = computed(() => this.accessToken() !== null);
  readonly isAdmin = computed(() => this.user()?.roles.includes('Admin') ?? false);

  /** Refresh em andamento, compartilhado: várias requisições com 401 geram um único refresh. */
  private refreshInFlight: Observable<string | null> | null = null;

  getAccessToken(): string | null {
    return this.accessToken();
  }

  /** Login (OAuth 2 password grant). Em caso de erro, o corpo segue o formato OAuthError. */
  login(username: string, password: string): Observable<User> {
    const body = new HttpParams()
      .set('grant_type', 'password')
      .set('username', username)
      .set('password', password);

    return this.http
      .post<TokenResponse>(this.tokenUrl, body, { withCredentials: true })
      .pipe(
        tap((res) => this.accessToken.set(res.access_token)),
        switchMap(() => this.loadUser()),
      );
  }

  /**
   * Gera um novo access token a partir do cookie. Nunca dá erro: devolve o token novo,
   * ou null se não houver sessão válida (nesse caso a sessão local é limpa).
   */
  refresh(): Observable<string | null> {
    if (!this.isBrowser) return of(null);

    this.refreshInFlight ??= this.http
      .post<TokenResponse>(`${this.tokenUrl}/refresh`, null, { withCredentials: true })
      .pipe(
        // 409 = outra aba renovou ao mesmo tempo; o cookie novo já chegou, basta repetir
        retry({
          count: 2,
          delay: (err) =>
            err instanceof HttpErrorResponse && err.status === 409
              ? timer(300)
              : throwError(() => err),
        }),
        map((res) => {
          this.accessToken.set(res.access_token);
          return res.access_token;
        }),
        catchError(() => {
          this.clearSession();
          return of(null);
        }),
        finalize(() => (this.refreshInFlight = null)),
        shareReplay(1),
      );

    return this.refreshInFlight;
  }

  /** Garante que há sessão (usa a da memória ou tenta o refresh). Usado pelos guards. */
  restoreSession(): Observable<boolean> {
    if (this.accessToken() && this.user()) return of(true);

    const token$ = this.accessToken() ? of(this.accessToken()) : this.refresh();
    return token$.pipe(
      switchMap((token) =>
        token
          ? this.loadUser().pipe(
              map(() => true),
              catchError(() => of(false)),
            )
          : of(false),
      ),
    );
  }

  loadUser(): Observable<User> {
    return this.http
      .get<User>(`${this.authUrl}/me`)
      .pipe(tap((user) => this.user.set(user)));
  }

  /** Encerra a sessão deste navegador. */
  logout(): void {
    this.http
      .post<void>(`${this.tokenUrl}/logout`, null, { withCredentials: true })
      .pipe(catchError(() => of(null)))
      .subscribe(() => this.endSession());
  }

  /** Encerra a sessão em todos os navegadores. */
  logoutAll(): void {
    this.http
      .post<void>(`${this.tokenUrl}/logout-all`, null, { withCredentials: true })
      .pipe(catchError(() => of(null)))
      .subscribe(() => this.endSession());
  }

  /** Limpa a sessão local e manda para o login (usado quando a sessão expira). */
  endSession(returnUrl?: string): void {
    this.clearSession();
    this.router.navigate(['/login'], returnUrl ? { queryParams: { returnUrl } } : {});
  }

  private clearSession(): void {
    this.accessToken.set(null);
    this.user.set(null);
  }
}
