import { HttpClient } from '@angular/common/http';
import { Injectable, inject } from '@angular/core';
import { Observable } from 'rxjs';
import { API_URL, STUDENTS_PATH } from '../../core/api-config';
import { AssignmentResponse } from '../students/students.models';
import { DistributionPlan, UpdateAssignmentRequest } from './assignments.models';

@Injectable({ providedIn: 'root' })
export class AssignmentsService {
  private readonly http = inject(HttpClient);
  private readonly studentsUrl = `${API_URL}${STUDENTS_PATH}`;

  getByStudent(studentId: number): Observable<AssignmentResponse[]> {
    return this.http.get<AssignmentResponse[]>(`${this.studentsUrl}/${studentId}/assignments`);
  }

  // Removes the assignment of one block (the student's other blocks are untouched) and its change requests.
  remove(studentId: number, studyBlockId: number): Observable<void> {
    return this.http.delete<void>(`${this.studentsUrl}/${studentId}/assignments/${studyBlockId}`);
  }

  // Rule-based distribution (capacity, category balance, seeded random). Not AI.
  previewDistribution(studyBlockId: number, seed?: number): Observable<DistributionPlan> {
    return this.http.post<DistributionPlan>(`${API_URL}/api/distribution/preview`, {
      studyBlockId,
      seed: seed ?? null,
    });
  }

  applyDistribution(studyBlockId: number, seed: number): Observable<DistributionPlan> {
    return this.http.post<DistributionPlan>(`${API_URL}/api/distribution/apply`, {
      studyBlockId,
      seed,
    });
  }

  update(
    studentId: number,
    studyBlockId: number,
    request: UpdateAssignmentRequest,
  ): Observable<void> {
    return this.http.put<void>(
      `${this.studentsUrl}/${studentId}/assignments/${studyBlockId}`,
      request,
    );
  }
}
