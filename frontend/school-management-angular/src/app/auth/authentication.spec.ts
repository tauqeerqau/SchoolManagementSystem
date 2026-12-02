import { HttpClient, HttpErrorResponse, provideHttpClient, withInterceptors } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { TestBed } from '@angular/core/testing';
import { ActivatedRouteSnapshot, Router, RouterStateSnapshot, provideRouter } from '@angular/router';
import { API_BASE_URL } from '../core/api/api-url';
import { AccessDeniedComponent } from './access-denied.component';
import { authInterceptor } from './auth.interceptor';
import { authenticationGuard, roleGuard } from './auth.guards';
import { AuthenticationService } from './authentication.service';
import { LoginResponse } from './authentication.models';

const successfulLogin: LoginResponse = {
  accessToken: 'test.jwt.token',
  expiresAt: new Date(Date.now() + 60_000).toISOString(),
  userId: 'user-1',
  email: 'admin@example.com',
  firstName: 'Ada',
  lastName: 'Admin',
  roles: ['Admin'],
};

describe('AuthenticationService', () => {
  let authentication: AuthenticationService;
  let http: HttpTestingController;

  beforeEach(() => {
    TestBed.configureTestingModule({
      providers: [provideRouter([{ path: 'login', component: AccessDeniedComponent }]), provideHttpClient(), provideHttpClientTesting()],
    });
    authentication = TestBed.inject(AuthenticationService);
    http = TestBed.inject(HttpTestingController);
  });

  afterEach(() => {
    authentication.logout();
    http.verify();
  });

  it('uses the backend login contract and stores the returned user and token in memory', () => {
    let response: LoginResponse | undefined;
    authentication.login({ email: successfulLogin.email, password: 'secret' }).subscribe((value) => response = value);

    const request = http.expectOne(`${API_BASE_URL}/auth/login`);
    expect(request.request.method).toBe('POST');
    expect(request.request.body).toEqual({ email: successfulLogin.email, password: 'secret' });
    request.flush(successfulLogin);

    expect(response).toEqual(successfulLogin);
    expect(authentication.currentUser()?.roles).toEqual(['Admin']);
    expect(authentication.getAccessToken()).toBe('test.jwt.token');
    expect(authentication.isAuthenticated()).toBe(true);
  });

  it('does not establish an authenticated state after login failure', () => {
    let receivedError: unknown;
    authentication.login({ email: successfulLogin.email, password: 'wrong' }).subscribe({ error: (error) => receivedError = error });
    http.expectOne(`${API_BASE_URL}/auth/login`).flush(
      { title: 'Invalid credentials.' },
      { status: 401, statusText: 'Unauthorized' },
    );

    expect(receivedError).toBeInstanceOf(HttpErrorResponse);
    expect(authentication.isAuthenticated()).toBe(false);
  });

  it('clears the session on logout and expires it at the backend-provided time', () => {
    authentication.login({ email: successfulLogin.email, password: 'secret' }).subscribe();
    http.expectOne(`${API_BASE_URL}/auth/login`).flush(successfulLogin);
    authentication.logout();
    expect(authentication.getAccessToken()).toBeNull();

    authentication.login({ email: successfulLogin.email, password: 'secret' }).subscribe();
    http.expectOne(`${API_BASE_URL}/auth/login`).flush({
      ...successfulLogin,
      expiresAt: new Date(Date.now() - 1).toISOString(),
    });
    expect(authentication.isAuthenticated()).toBe(false);
  });
});

describe('authInterceptor', () => {
  let authentication: AuthenticationService;
  let http: HttpTestingController;

  beforeEach(() => {
    TestBed.configureTestingModule({
      providers: [
        provideRouter([{ path: 'login', component: AccessDeniedComponent }]),
        provideHttpClient(withInterceptors([authInterceptor])),
        provideHttpClientTesting(),
      ],
    });
    authentication = TestBed.inject(AuthenticationService);
    http = TestBed.inject(HttpTestingController);
  });

  afterEach(() => {
    authentication.logout();
    http.verify();
  });

  it('does not attach a bearer token to login but attaches it to protected API requests', () => {
    authentication.login({ email: successfulLogin.email, password: 'secret' }).subscribe();
    const login = http.expectOne(`${API_BASE_URL}/auth/login`);
    expect(login.request.headers.has('Authorization')).toBe(false);
    login.flush(successfulLogin);

    TestBed.inject(HttpClient).get(`${API_BASE_URL}/students`).subscribe();
    const students = http.expectOne(`${API_BASE_URL}/students`);
    expect(students.request.headers.get('Authorization')).toBe('Bearer test.jwt.token');
    students.flush([]);

    TestBed.inject(HttpClient).post(`${API_BASE_URL}/auth/register`, {}).subscribe();
    const registration = http.expectOne(`${API_BASE_URL}/auth/register`);
    expect(registration.request.headers.get('Authorization')).toBe('Bearer test.jwt.token');
    registration.flush({});
  });

  it('does not attach credentials to requests outside the configured API origin', () => {
    authentication.login({ email: successfulLogin.email, password: 'secret' }).subscribe();
    http.expectOne(`${API_BASE_URL}/auth/login`).flush(successfulLogin);
    TestBed.inject(HttpClient).get('https://example.test/data').subscribe();
    const request = http.expectOne('https://example.test/data');
    expect(request.request.headers.has('Authorization')).toBe(false);
    request.flush({});
  });

  it('clears authentication after a protected request returns 401', () => {
    authentication.login({ email: successfulLogin.email, password: 'secret' }).subscribe();
    http.expectOne(`${API_BASE_URL}/auth/login`).flush(successfulLogin);
    TestBed.inject(HttpClient).get(`${API_BASE_URL}/students`).subscribe({ error: () => undefined });
    http.expectOne(`${API_BASE_URL}/students`).flush({}, { status: 401, statusText: 'Unauthorized' });
    expect(authentication.isAuthenticated()).toBe(false);
  });
});

describe('route guards', () => {
  beforeEach(() => TestBed.configureTestingModule({
    providers: [provideRouter([{ path: 'login', component: AccessDeniedComponent }]), provideHttpClient(), provideHttpClientTesting()],
  }));

  it('redirects anonymous users to login with their requested URL', () => {
    const result = TestBed.runInInjectionContext(() => authenticationGuard(
      {} as ActivatedRouteSnapshot,
      { url: '/students' } as RouterStateSnapshot,
    ));
    expect(TestBed.inject(Router).serializeUrl(result as ReturnType<Router['createUrlTree']>))
      .toBe('/login?returnUrl=%2Fstudents');
  });

  it('allows an authenticated user past the authentication guard', () => {
    const authentication = TestBed.inject(AuthenticationService);
    authentication.login({ email: successfulLogin.email, password: 'secret' }).subscribe();
    TestBed.inject(HttpTestingController).expectOne(`${API_BASE_URL}/auth/login`).flush(successfulLogin);

    const result = TestBed.runInInjectionContext(() => authenticationGuard(
      {} as ActivatedRouteSnapshot,
      { url: '/students' } as RouterStateSnapshot,
    ));
    expect(result).toBe(true);
    authentication.logout();
  });

  it('allows only users with a configured role', () => {
    const authentication = TestBed.inject(AuthenticationService);
    authentication.login({ email: successfulLogin.email, password: 'secret' }).subscribe();
    TestBed.inject(HttpTestingController).expectOne(`${API_BASE_URL}/auth/login`).flush(successfulLogin);
    const result = TestBed.runInInjectionContext(() => roleGuard(
      { data: { roles: ['Admin'] } } as unknown as ActivatedRouteSnapshot,
      {} as RouterStateSnapshot,
    ));
    expect(result).toBe(true);
    authentication.logout();
  });

  it('redirects an authenticated user when their role is not permitted', () => {
    const authentication = TestBed.inject(AuthenticationService);
    authentication.login({ email: successfulLogin.email, password: 'secret' }).subscribe();
    TestBed.inject(HttpTestingController).expectOne(`${API_BASE_URL}/auth/login`).flush({
      ...successfulLogin,
      roles: ['Teacher'],
    });

    const result = TestBed.runInInjectionContext(() => roleGuard(
      { data: { roles: ['Admin'] } } as unknown as ActivatedRouteSnapshot,
      {} as RouterStateSnapshot,
    ));
    expect(TestBed.inject(Router).serializeUrl(result as ReturnType<Router['createUrlTree']>))
      .toBe('/access-denied');
    authentication.logout();
  });
});
