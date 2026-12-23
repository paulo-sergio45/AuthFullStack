import { TestBed } from '@angular/core/testing';
import { provideHttpClient } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { ActivatedRouteSnapshot, provideRouter, RouterStateSnapshot, UrlTree } from '@angular/router';
import { Observable } from 'rxjs';
import { authGuard } from './auth.guard';
import { environment } from '../../environments/environment';

describe('authGuard', () => {
  beforeEach(() => {
    TestBed.configureTestingModule({
      providers: [provideRouter([]), provideHttpClient(), provideHttpClientTesting()],
    });
  });

  it('sem sessão redireciona para /login com returnUrl', () => {
    const result$ = TestBed.runInInjectionContext(() =>
      authGuard({} as ActivatedRouteSnapshot, { url: '/home' } as RouterStateSnapshot),
    ) as Observable<boolean | UrlTree>;

    let result: boolean | UrlTree | undefined;
    result$.subscribe((r) => (result = r));

    TestBed.inject(HttpTestingController)
      .expectOne(`${environment.apiUrl}${environment.apiPathToken}/refresh`)
      .flush({}, { status: 401, statusText: 'Unauthorized' });

    expect(result instanceof UrlTree).toBe(true);
    expect((result as UrlTree).toString()).toBe('/login?returnUrl=%2Fhome');
  });
});
