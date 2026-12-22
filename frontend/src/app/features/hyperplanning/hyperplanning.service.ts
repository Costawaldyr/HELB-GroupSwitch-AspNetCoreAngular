import { HttpClient, HttpParams } from '@angular/common/http';
import { Injectable, inject } from '@angular/core';
import { Observable, repeat, takeWhile, timeout } from 'rxjs';
import { API_URL } from '../../core/api-config';
import {
  ImportDetailsDto,
  ImportRunDto,
  ScheduleQuery,
  ScheduleResponse,
} from './hyperplanning.models';

const IMPORT_POLLING_DELAY_MS = 3000;
const IMPORT_TIMEOUT_MS = 30 * 60 * 1000;
const RUNNING_STATUS = 'Running';

function toWeekParams(query: ScheduleQuery): HttpParams {
  return new HttpParams()
    .set('group', query.group)
    .set('firstWeek', query.firstWeek)
    .set('lastWeek', query.lastWeek);
}

@Injectable({ providedIn: 'root' })
export class HyperplanningService {
  private readonly http = inject(HttpClient);
  private readonly groupsUrl = `${API_URL}/api/hyperplanning/groups`;
  private readonly schedulesUrl = `${API_URL}/api/schedules`;
  private readonly importsUrl = `${API_URL}/api/hyperplanning/imports`;

  getGroups(): Observable<string[]> {
    return this.http.get<string[]>(this.groupsUrl);
  }

  getSchedule(query: ScheduleQuery): Observable<ScheduleResponse> {
    return this.http.get<ScheduleResponse>(this.schedulesUrl, { params: toWeekParams(query) });
  }

  startImport(query: ScheduleQuery): Observable<ImportRunDto> {
    return this.http.post<ImportRunDto>(this.importsUrl, null, { params: toWeekParams(query) });
  }

  // No group: the API imports every Hyperplanning promotion. Without weeks, the API uses its default range.
  startFullImport(firstWeek?: number, lastWeek?: number): Observable<ImportRunDto> {
    let params = new HttpParams();
    if (firstWeek !== undefined && lastWeek !== undefined) {
      params = params.set('firstWeek', firstWeek).set('lastWeek', lastWeek);
    }
    return this.http.post<ImportRunDto>(this.importsUrl, null, { params });
  }

  getLatestImports(): Observable<ImportRunDto[]> {
    return this.http.get<ImportRunDto[]>(this.importsUrl);
  }

  getImport(id: number): Observable<ImportDetailsDto> {
    return this.http.get<ImportDetailsDto>(`${this.importsUrl}/${id}`);
  }

  cancelImport(id: number): Observable<void> {
    return this.http.post<void>(`${this.importsUrl}/${id}/cancel`, null);
  }

  pollImport(id: number): Observable<ImportDetailsDto> {
    return this.http.get<ImportDetailsDto>(`${this.importsUrl}/${id}`).pipe(
      repeat({ delay: IMPORT_POLLING_DELAY_MS }),
      takeWhile((details) => details.run.status === RUNNING_STATUS, true),
      timeout({ first: IMPORT_TIMEOUT_MS }),
    );
  }
}
