import { TestBed } from '@angular/core/testing';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { provideHttpClient } from '@angular/common/http';
import { provideRouter } from '@angular/router';
import { AuthService } from './auth.service';
import { environment } from '../../environments/environment';
import { User } from '../model/User';

describe('AuthService', () => {
  let service: AuthService;
  let httpMock: HttpTestingController;

  const tokenUrl = environment.apiUrl + environment.apiPathToken;
  const meUrl = `${environment.apiUrl}${environment.apiPathAuth}/me`;
  const user: User = {
    id: '1',
    email: 'admin@teste.com',
    username: 'admin',
    emailConfirmed: true,
    roles: ['Admin'],
  };
  const tokenBody = { access_token: 'abc', token_type: 'bearer', expires_in: 900 };

  beforeEach(() => {
    TestBed.configureTestingModule({
      providers: [provideRouter([]), provideHttpClient(), provideHttpClientTesting()],
    });
    service = TestBed.inject(AuthService);
    httpMock = TestBed.inject(HttpTestingController);
  });

  afterEach(() => httpMock.verify());

  it('login envia password grant em form-urlencoded e carrega o usuário', () => {
    let result: User | undefined;
    service.login('admin@teste.com', 'Admin@Admin123').subscribe((u) => (result = u));

    const req = httpMock.expectOne(tokenUrl);
    expect(req.request.method).toBe('POST');
    expect(req.request.withCredentials).toBe(true);
    expect(req.request.body.toString()).toBe(
      'grant_type=password&username=admin@teste.com&password=Admin@Admin123',
    );
    req.flush(tokenBody);

    httpMock.expectOne(meUrl).flush(user);

    expect(result).toEqual(user);
    expect(service.getAccessToken()).toBe('abc');
    expect(service.isAuthenticated()).toBe(true);
    expect(service.isAdmin()).toBe(true);
  });

  it('refresh simultâneos geram uma única chamada', () => {
    const tokens: (string | null)[] = [];
    service.refresh().subscribe((t) => tokens.push(t));
    service.refresh().subscribe((t) => tokens.push(t));

    const req = httpMock.expectOne(`${tokenUrl}/refresh`);
    expect(req.request.withCredentials).toBe(true);
    req.flush(tokenBody);

    expect(tokens).toEqual(['abc', 'abc']);
  });

  it('refresh com 401 limpa a sessão e devolve null', () => {
    let token: string | null | undefined;
    service.refresh().subscribe((t) => (token = t));

    httpMock
      .expectOne(`${tokenUrl}/refresh`)
      .flush({ error: 'invalid_grant' }, { status: 401, statusText: 'Unauthorized' });

    expect(token).toBeNull();
    expect(service.isAuthenticated()).toBe(false);
  });
});
