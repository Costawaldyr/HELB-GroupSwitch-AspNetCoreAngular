import { HttpClient } from '@angular/common/http';
import { Injectable, inject } from '@angular/core';
import { Observable } from 'rxjs';
import { API_URL } from '../../core/api-config';

// Mirrors VirtualCategoryDetailResponse of the API.
export interface VirtualCategoryDto {
  readonly id: number;
  readonly code: string;
  readonly name: string;
  readonly studentCount: number;
}

@Injectable({ providedIn: 'root' })
export class CategoriesService {
  private readonly http = inject(HttpClient);
  private readonly categoriesUrl = `${API_URL}/api/categories`;

  getAll(): Observable<VirtualCategoryDto[]> {
    return this.http.get<VirtualCategoryDto[]>(this.categoriesUrl);
  }

  create(code: string, name: string): Observable<VirtualCategoryDto> {
    return this.http.post<VirtualCategoryDto>(this.categoriesUrl, { code, name });
  }

  rename(id: number, name: string): Observable<void> {
    return this.http.put<void>(`${this.categoriesUrl}/${id}`, { name });
  }

  remove(id: number): Observable<void> {
    return this.http.delete<void>(`${this.categoriesUrl}/${id}`);
  }

  setStudentCategories(studentId: number, categoryIds: readonly number[]): Observable<void> {
    return this.http.put<void>(`${API_URL}/api/students/${studentId}/categories`, { categoryIds });
  }
}
