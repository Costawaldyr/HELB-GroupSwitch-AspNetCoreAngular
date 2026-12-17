import { HttpClient } from '@angular/common/http';
import { Injectable, inject } from '@angular/core';
import { Observable } from 'rxjs';
import { ADMINS_PATH, API_URL } from '../../core/api-config';
import { AdminResponse, CreateAdminRequest } from './admins.models';

@Injectable({ providedIn: 'root' })
export class AdminsService {
  private readonly http = inject(HttpClient);
  private readonly adminsUrl = `${API_URL}${ADMINS_PATH}`;

  create(request: CreateAdminRequest): Observable<AdminResponse> {
    return this.http.post<AdminResponse>(this.adminsUrl, request);
  }
}
