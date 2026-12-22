import { HttpClient, HttpParams } from '@angular/common/http';
import { Injectable, inject } from '@angular/core';
import { Observable } from 'rxjs';
import { API_URL } from '../../core/api-config';

export type ExportFormat = 'csv' | 'pdf';

export interface ExportScope {
  readonly studyBlockId?: number;
  readonly studentGroupId?: number;
}

export interface ImportLineError {
  readonly lineNumber: number;
  readonly message: string;
}

// Mirrors CsvImportReport of the API.
export interface CsvImportReport {
  readonly importedCount: number;
  readonly errors: ImportLineError[];
}

@Injectable({ providedIn: 'root' })
export class FilesService {
  private readonly http = inject(HttpClient);
  private readonly filesUrl = `${API_URL}/api/files/students`;

  importStudents(file: File): Observable<CsvImportReport> {
    return this.upload(`${this.filesUrl}/import`, file);
  }

  importGroups(file: File): Observable<CsvImportReport> {
    return this.upload(`${API_URL}/api/files/groups/import`, file);
  }

  importAssignments(file: File): Observable<CsvImportReport> {
    return this.upload(`${API_URL}/api/files/assignments/import`, file);
  }

  // The documented file names tell which of the three CSV files it is: groupes.csv, etudiants.csv or affectations.csv.
  importByFileName(file: File): Observable<CsvImportReport> | null {
    const name = file.name.toLowerCase();

    if (name.startsWith('groupes')) {
      return this.importGroups(file);
    }
    if (name.startsWith('etudiants')) {
      return this.importStudents(file);
    }
    if (name.startsWith('affectations')) {
      return this.importAssignments(file);
    }
    return null;
  }

  private upload(url: string, file: File): Observable<CsvImportReport> {
    const body = new FormData();
    body.append('file', file, file.name);

    return this.http.post<CsvImportReport>(url, body);
  }

  exportGroups(format: ExportFormat, scope: ExportScope): Observable<Blob> {
    let params = new HttpParams();
    if (scope.studyBlockId !== undefined) {
      params = params.set('studyBlockId', scope.studyBlockId);
    }
    if (scope.studentGroupId !== undefined) {
      params = params.set('studentGroupId', scope.studentGroupId);
    }

    return this.http.get(`${this.filesUrl}/export/${format}`, { params, responseType: 'blob' });
  }
}
