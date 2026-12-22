import { HttpClient } from '@angular/common/http';
import { Injectable, inject } from '@angular/core';
import { Observable } from 'rxjs';
import { API_URL } from '../api-config';

// Mirrors ChangeRequestResponse of the API.
export interface ChangeRequestDto {
  readonly id: number;
  readonly studentId: number;
  readonly studyBlockId: number;
  readonly fromGroupId: number;
  readonly toGroupId: number;
  readonly reason: string;
  readonly status: string;
  readonly createdAtUtc: string;
}

// Mirrors RequestTimetableResponse of the API: overlaps computed by the backend from the imported Hyperplanning timetables.
export type TimetableStatus = 'NoOverlap' | 'Overlaps' | 'Unknown';

export interface SessionOverlapDto {
  readonly groupActivity: string;
  readonly groupStart: string;
  readonly groupEnd: string;
  readonly otherBlockName: string;
  readonly otherActivity: string;
  readonly otherStart: string;
  readonly otherEnd: string;
}

export interface UnverifiedWeekDto {
  readonly blockName: string;
  readonly academicYear: string;
  readonly weekNumber: number;
}

export interface TimetableCheckDto {
  readonly status: TimetableStatus;
  readonly message: string;
  readonly overlapCount: number;
  readonly overlaps: readonly SessionOverlapDto[];
  readonly unverifiedWeeks: readonly UnverifiedWeekDto[];
}

export interface GroupTimetableDto {
  readonly groupId: number;
  readonly groupName: string;
  readonly check: TimetableCheckDto;
}

export interface RequestTimetableDto {
  readonly changeRequestId: number;
  readonly otherBlockNames: readonly string[];
  readonly current: GroupTimetableDto;
  readonly target: GroupTimetableDto;
}

// Mirrors RequestAnalysisResponse of the API: what the AI understood from the free-text reason (administrator only).
export interface RequestAnalysisDto {
  readonly summary: string;
  readonly preferences: readonly string[];
  readonly mandatoryConstraints: readonly string[];
  readonly mentionedActivities: readonly string[];
  readonly pointsToVerify: readonly string[];
  readonly missingInformation: readonly string[];
}

// Mirrors CandidateSolutionsResponse of the API: candidate solutions found by the backend (direct move
// or swap cycle), each re-checked deterministically; the AI only explains, it never decides compatibility.
export type SolutionKind = 'Direct' | 'SwapCycle';

export interface SolutionMoveDto {
  readonly changeRequestId: number;
  readonly studentId: number;
  readonly studentName: string;
  readonly fromGroupName: string;
  readonly toGroupName: string;
  readonly timetableStatus: TimetableStatus;
}

export interface CandidateSolutionDto {
  readonly kind: SolutionKind;
  readonly moves: readonly SolutionMoveDto[];
  readonly overallTimetableStatus: TimetableStatus;
  readonly presentedAsCompatible: boolean;
  readonly explanation: string;
}

export interface CandidateSolutionsDto {
  readonly changeRequestId: number;
  readonly aiAnalysisAvailable: boolean;
  readonly analysis: RequestAnalysisDto | null;
  readonly candidates: readonly CandidateSolutionDto[];
}

@Injectable({ providedIn: 'root' })
export class ChangeRequestsService {
  private readonly http = inject(HttpClient);
  private readonly changeRequestsUrl = `${API_URL}/api/change-requests`;

  getPending(): Observable<ChangeRequestDto[]> {
    return this.http.get<ChangeRequestDto[]>(this.changeRequestsUrl);
  }

  getByStudent(studentId: number): Observable<ChangeRequestDto[]> {
    return this.http.get<ChangeRequestDto[]>(`${this.changeRequestsUrl}/by-student/${studentId}`);
  }

  checkTimetable(id: number): Observable<RequestTimetableDto> {
    return this.http.get<RequestTimetableDto>(`${this.changeRequestsUrl}/${id}/timetable-check`);
  }

  analyze(id: number): Observable<RequestAnalysisDto> {
    return this.http.post<RequestAnalysisDto>(`${this.changeRequestsUrl}/${id}/analysis`, null);
  }

  getSolutions(id: number): Observable<CandidateSolutionsDto> {
    return this.http.get<CandidateSolutionsDto>(`${this.changeRequestsUrl}/${id}/solutions`);
  }

  approve(id: number): Observable<void> {
    return this.http.post<void>(`${this.changeRequestsUrl}/${id}/approve`, null);
  }

  reject(id: number): Observable<void> {
    return this.http.post<void>(`${this.changeRequestsUrl}/${id}/reject`, null);
  }
}
