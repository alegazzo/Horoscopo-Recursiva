import { inject, Injectable } from '@angular/core';
import { HttpClient } from '@angular/common/http';
import { environment } from '../../environments/environment';
import type { DashboardDto, UpdateProfileRequest, UserDto } from '../models/api.models';

@Injectable({ providedIn: 'root' })
export class HoroscopeService {
  private readonly http = inject(HttpClient);

  getDashboard() {
    return this.http.get<DashboardDto>(`${environment.apiUrl}/dashboard`);
  }

  getProfile() {
    return this.http.get<UserDto>(`${environment.apiUrl}/profile`);
  }

  updateProfile(request: UpdateProfileRequest) {
    return this.http.put<UserDto>(`${environment.apiUrl}/profile`, request);
  }
}
