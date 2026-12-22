import { HttpClient } from '@angular/common/http';
import { Injectable, inject } from '@angular/core';
import { Observable } from 'rxjs';
import { API_URL } from '../../core/api-config';
import {
  CreateStudentGroupRequest,
  StudentGroup,
  StudyBlock,
  StudyBlockRequest,
  UpdateStudentGroupRequest,
} from './groups.models';

@Injectable({ providedIn: 'root' })
export class GroupsService {
  private readonly http = inject(HttpClient);
  private readonly blocksUrl = `${API_URL}/api/blocks`;
  private readonly groupsUrl = `${API_URL}/api/student-groups`;

  getBlocks(): Observable<StudyBlock[]> {
    return this.http.get<StudyBlock[]>(this.blocksUrl);
  }

  getGroups(studyBlockId: number): Observable<StudentGroup[]> {
    return this.http.get<StudentGroup[]>(this.groupsUrl, { params: { studyBlockId } });
  }

  createBlock(request: StudyBlockRequest): Observable<StudyBlock> {
    return this.http.post<StudyBlock>(this.blocksUrl, request);
  }

  updateBlock(id: number, request: StudyBlockRequest): Observable<void> {
    return this.http.put<void>(`${this.blocksUrl}/${id}`, request);
  }

  deleteBlock(id: number): Observable<void> {
    return this.http.delete<void>(`${this.blocksUrl}/${id}`);
  }

  createGroup(request: CreateStudentGroupRequest): Observable<StudentGroup> {
    return this.http.post<StudentGroup>(this.groupsUrl, request);
  }

  updateGroup(id: number, request: UpdateStudentGroupRequest): Observable<void> {
    return this.http.put<void>(`${this.groupsUrl}/${id}`, request);
  }

  deleteGroup(id: number): Observable<void> {
    return this.http.delete<void>(`${this.groupsUrl}/${id}`);
  }
}
