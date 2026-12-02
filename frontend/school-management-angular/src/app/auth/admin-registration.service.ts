import { HttpClient } from '@angular/common/http';
import { inject, Injectable } from '@angular/core';
import { Observable } from 'rxjs';
import { API_BASE_URL } from '../core/api/api-url';
import { AdminRegistrationRequest, AdminRegistrationResponse } from './admin-registration.models';

@Injectable({ providedIn: 'root' })
export class AdminRegistrationService {
  private readonly http = inject(HttpClient);

  register(request: AdminRegistrationRequest): Observable<AdminRegistrationResponse> {
    return this.http.post<AdminRegistrationResponse>(`${API_BASE_URL}/auth/register`, request);
  }
}
