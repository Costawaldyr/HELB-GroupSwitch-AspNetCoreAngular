import { HttpClient, HttpParams } from '@angular/common/http';
import { Injectable, inject } from '@angular/core';
import { Observable } from 'rxjs';
import { API_URL, STUDENTS_PATH } from '../../core/api-config';
import {
  CreateStudentRequest,
  PagedResponse,
  StudentListQuery,
  StudentResponse,
  UpdateStudentRequest,
} from './students.models';

@Injectable({ providedIn: 'root' })
export class StudentsService {
  private readonly http = inject(HttpClient);
  private readonly studentsUrl = `${API_URL}${STUDENTS_PATH}`;

  getPage(query: StudentListQuery): Observable<PagedResponse<StudentResponse>> {
    return this.http.get<PagedResponse<StudentResponse>>(this.studentsUrl, {
      params: this.toParams(query),
    });
  }

  getById(id: number): Observable<StudentResponse> {
    return this.http.get<StudentResponse>(`${this.studentsUrl}/${id}`);
  }

  create(request: CreateStudentRequest): Observable<StudentResponse> {
    return this.http.post<StudentResponse>(this.studentsUrl, request);
  }

  update(id: number, request: UpdateStudentRequest): Observable<void> {
    return this.http.put<void>(`${this.studentsUrl}/${id}`, request);
  }

  delete(id: number): Observable<void> {
    return this.http.delete<void>(`${this.studentsUrl}/${id}`);
  }

  private toParams(query: StudentListQuery): HttpParams {
    let params = new HttpParams().set('page', query.page).set('pageSize', query.pageSize);

    if (query.search) {
      params = params.set('search', query.search);
    }
    if (query.studyBlockId !== undefined) {
      params = params.set('studyBlockId', query.studyBlockId);
    }
    if (query.virtualCategoryId !== undefined) {
      params = params.set('virtualCategoryId', query.virtualCategoryId);
    }
    if (query.isAssigned !== undefined) {
      params = params.set('isAssigned', query.isAssigned);
    }

    return params;
  }
}
