import { HttpClient, provideHttpClient, withInterceptors } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { TestBed } from '@angular/core/testing';
import { Router, provideRouter } from '@angular/router';
import { API_BASE_URL } from '../core/api/api-url';
import { AccessDeniedComponent } from './access-denied.component';
import { authInterceptor } from './auth.interceptor';
import { AuthenticationService } from './authentication.service';
import { AdminRegistrationComponent } from './admin-registration.component';
import { routes } from '../app.routes';

describe('AdminRegistrationComponent', () => {
  beforeEach(async () => {
    await TestBed.configureTestingModule({
      imports: [AdminRegistrationComponent, AccessDeniedComponent],
      providers: [
        provideRouter([{ path: 'login', component: AccessDeniedComponent }]),
        provideHttpClient(withInterceptors([authInterceptor])),
        provideHttpClientTesting(),
      ],
    }).compileComponents();
  });

  afterEach(() => {
    TestBed.inject(AuthenticationService).logout();
    vi.useRealTimers();
  });

  it('validates required fields and matching passwords without a role selector', () => {
    const fixture = TestBed.createComponent(AdminRegistrationComponent);
    fixture.detectChanges();
    fixture.componentInstance.submit();
    fixture.detectChanges();

    expect(fixture.componentInstance.form.invalid).toBe(true);
    expect(fixture.nativeElement.querySelector('select')).toBeNull();
    expect(fixture.nativeElement.textContent).toContain('First name is required.');
    TestBed.inject(HttpTestingController).expectNone(`${API_BASE_URL}/auth/register`);
  });

  it('posts the registration contract with the Admin bearer token and shows success', () => {
    vi.useFakeTimers();
    const authentication = TestBed.inject(AuthenticationService);
    authentication.login({ email: 'admin@example.com', password: 'secret' }).subscribe();
    TestBed.inject(HttpTestingController).expectOne(`${API_BASE_URL}/auth/login`).flush({
      accessToken: 'admin.jwt.token',
      expiresAt: new Date(Date.now() + 60_000).toISOString(),
      userId: 'admin-1',
      email: 'admin@example.com',
      firstName: 'Ada',
      lastName: 'Admin',
      roles: ['Admin'],
    });

    const fixture = TestBed.createComponent(AdminRegistrationComponent);
    fixture.detectChanges();
    const navigate = vi.spyOn(TestBed.inject(Router), 'navigateByUrl').mockResolvedValue(true);
    fixture.componentInstance.form.setValue({
      firstName: 'Taylor',
      lastName: 'Admin',
      email: 'taylor@example.com',
      password: 'V3ryStr0ng!Pass',
      confirmPassword: 'V3ryStr0ng!Pass',
    });
    fixture.componentInstance.submit();

    const request = TestBed.inject(HttpTestingController).expectOne(`${API_BASE_URL}/auth/register`);
    expect(request.request.method).toBe('POST');
    expect(request.request.headers.get('Authorization')).toBe('Bearer admin.jwt.token');
    expect(request.request.body).toEqual({
      firstName: 'Taylor',
      lastName: 'Admin',
      email: 'taylor@example.com',
      password: 'V3ryStr0ng!Pass',
      confirmPassword: 'V3ryStr0ng!Pass',
    });
    request.flush({ userId: 'new-admin', firstName: 'Taylor', lastName: 'Admin', email: 'taylor@example.com' });
    fixture.detectChanges();
    expect(fixture.componentInstance.successMessage()).toContain('Admin account created');
    vi.advanceTimersByTime(800);
    expect(navigate).toHaveBeenCalledWith('/students');
  });

  it('shows backend validation errors', () => {
    const fixture = TestBed.createComponent(AdminRegistrationComponent);
    fixture.detectChanges();
    fixture.componentInstance.form.setValue({
      firstName: 'Taylor',
      lastName: 'Admin',
      email: 'taylor@example.com',
      password: 'V3ryStr0ng!Pass',
      confirmPassword: 'V3ryStr0ng!Pass',
    });
    fixture.componentInstance.submit();
    TestBed.inject(HttpTestingController).expectOne(`${API_BASE_URL}/auth/register`).flush(
      { errors: { Password: ['The password does not meet the security requirements.'] } },
      { status: 400, statusText: 'Bad Request' },
    );

    expect(fixture.componentInstance.errorMessages()).toContain(
      'The password does not meet the security requirements.',
    );
  });

  it('protects the registration route for Admin role only', () => {
    const registrationRoute = routes.find((route) => route.path === 'admin/register');
    expect(registrationRoute?.data?.['roles']).toEqual(['Admin']);
  });
});
