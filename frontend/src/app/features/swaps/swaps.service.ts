import { HttpClient } from '@angular/common/http';
import { Injectable, inject } from '@angular/core';
import { Observable } from 'rxjs';
import { API_URL } from '../../core/api-config';

// Mirrors SwapStepResponse and SwapProposalResponse of the API.
export interface SwapStepDto {
  readonly changeRequestId: number;
  readonly studentId: number;
  readonly studentName: string;
  readonly fromGroupId: number;
  readonly fromGroupName: string;
  readonly toGroupId: number;
  readonly toGroupName: string;
}

export interface SwapProposalDto {
  readonly studyBlockId: number;
  readonly studyBlockName: string;
  readonly steps: readonly SwapStepDto[];
}

@Injectable({ providedIn: 'root' })
export class SwapsService {
  private readonly http = inject(HttpClient);
  private readonly swapsUrl = `${API_URL}/api/swaps`;

  getProposals(): Observable<SwapProposalDto[]> {
    return this.http.get<SwapProposalDto[]>(`${this.swapsUrl}/proposals`);
  }

  apply(changeRequestIds: readonly number[]): Observable<void> {
    return this.http.post<void>(`${this.swapsUrl}/apply`, { changeRequestIds });
  }
}
