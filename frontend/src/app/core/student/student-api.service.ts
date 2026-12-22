import { HttpClient } from '@angular/common/http';
import { Injectable, inject } from '@angular/core';
import { Observable } from 'rxjs';
import { API_URL } from '../api-config';
import { ChangeRequestDto } from '../requests/change-requests.service';

// Mirrors MyAssignmentResponse of the API.
export interface MyAssignmentDto {
  readonly assignmentId: number;
  readonly studyBlockId: number;
  readonly studyBlockName: string;
  readonly groupId: number;
  readonly groupName: string;
  readonly groupCapacity: number | null;
}

// Mirrors MyGroupOptionResponse of the API.
export interface MyGroupOptionDto {
  readonly id: number;
  readonly name: string;
  readonly capacity: number | null;
}

export interface NewMyRequest {
  readonly studyBlockId: number;
  readonly targetGroupId: number;
  readonly reason: string;
}

// Presentation helpers for the status text of ChangeRequestResponse.
export function requestStatusLabel(status: string): string {
  switch (status) {
    case 'Approved':
      return 'Accepted';
    case 'Rejected':
      return 'Refused';
    default:
      return status;
  }
}

export function requestStatusClass(status: string): string {
  switch (status) {
    case 'Pending':
      return 'status-pending';
    case 'Approved':
      return 'status-accepted';
    case 'Rejected':
      return 'status-refused';
    case 'Cancelled':
      return 'status-cancelled';
    default:
      return '';
  }
}

// Everything a student can read or send about their own data (api/me, Student role only).
@Injectable({ providedIn: 'root' })
export class StudentApiService {
  private readonly http = inject(HttpClient);
  private readonly meUrl = `${API_URL}/api/me`;

  getAssignments(): Observable<MyAssignmentDto[]> {
    return this.http.get<MyAssignmentDto[]>(`${this.meUrl}/assignments`);
  }

  getGroupsOfBlock(studyBlockId: number): Observable<MyGroupOptionDto[]> {
    return this.http.get<MyGroupOptionDto[]>(`${this.meUrl}/study-blocks/${studyBlockId}/groups`);
  }

  getRequests(): Observable<ChangeRequestDto[]> {
    return this.http.get<ChangeRequestDto[]>(`${this.meUrl}/requests`);
  }

  cancelRequest(requestId: number): Observable<void> {
    return this.http.post<void>(`${this.meUrl}/requests/${requestId}/cancel`, null);
  }

  createRequest(request: NewMyRequest): Observable<ChangeRequestDto> {
    return this.http.post<ChangeRequestDto>(`${this.meUrl}/requests`, request);
  }
}
