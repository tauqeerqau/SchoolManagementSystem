import { provideHttpClient, withInterceptors } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { TestBed } from '@angular/core/testing';
import { Router, provideRouter } from '@angular/router';
import { API_BASE_URL } from '../core/api/api-url';
import { authInterceptor } from './auth.interceptor';
import { LoginComponent } from './login.component';

describe('LoginComponent', () => {
  beforeEach(async () => {
    await TestBed.configureTestingModule({
      imports: [LoginComponent],
      providers: [
        provideRouter([]),
        provideHttpClient(withInterceptors([authInterceptor])),
        provideHttpClientTesting(),
      ],
    }).compileComponents();
  });

  it('validates required fields and email format before sending a request', () => {
    const fixture = TestBed.createComponent(LoginComponent);
    fixture.detectChanges();
    fixture.componentInstance.submit();
    fixture.detectChanges();

    expect(fixture.componentInstance.form.invalid).toBe(true);
    expect(fixture.nativeElement.textContent).toContain('Email is required.');
    TestBed.inject(HttpTestingController).expectNone(`${API_BASE_URL}/auth/login`);
  });

  it('navigates after successful login and displays a useful error after failure', () => {
    const fixture = TestBed.createComponent(LoginComponent);
    fixture.detectChanges();
    const router = TestBed.inject(Router);
    const navigate = vi.spyOn(router, 'navigateByUrl').mockResolvedValue(true);
    const http = TestBed.inject(HttpTestingController);
    const component = fixture.componentInstance;

    component.form.setValue({ email: 'admin@example.com', password: 'secret' });
    component.submit();
    http.expectOne(`${API_BASE_URL}/auth/login`).flush({
      accessToken: 'jwt',
      expiresAt: new Date(Date.now() + 60_000).toISOString(),
      userId: 'admin-1',
      email: 'admin@example.com',
      firstName: 'Ada',
      lastName: 'Admin',
      roles: ['Admin'],
    });
    expect(navigate).toHaveBeenCalledWith('/students');
    expect(component.submitting()).toBe(false);

    component.form.setValue({ email: 'admin@example.com', password: 'wrong' });
    component.submit();
    http.expectOne(`${API_BASE_URL}/auth/login`).flush(
      { title: 'Invalid credentials.' },
      { status: 401, statusText: 'Unauthorized' },
    );
    fixture.detectChanges();
    expect(component.errorMessage()).toBe('Email or password is incorrect.');
    expect(navigate).toHaveBeenCalledTimes(1);
    http.verify();
  });
});
