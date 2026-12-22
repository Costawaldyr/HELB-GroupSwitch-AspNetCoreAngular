import { HttpClient } from '@angular/common/http';
import { Injectable, inject } from '@angular/core';
import { Observable } from 'rxjs';
import { API_URL } from '../../../core/api-config';

// Mirrors AiSettingsResponse of the API. The API key is never sent back: only a masked form.
export interface AiSettingsDto {
  readonly provider: string;
  readonly model: string;
  readonly hasApiKey: boolean;
  readonly maskedApiKey: string | null;
  readonly keySource: 'None' | 'Stored' | 'Configuration';
  readonly isStored: boolean;
  readonly availableProviders: readonly string[];
}

export interface AiConnectionTestDto {
  readonly success: boolean;
  readonly message: string;
  readonly provider: string;
  readonly model: string;
  readonly durationMilliseconds: number;
}

@Injectable({ providedIn: 'root' })
export class AiSettingsApiService {
  private readonly http = inject(HttpClient);
  private readonly settingsUrl = `${API_URL}/api/settings/ai`;

  get(): Observable<AiSettingsDto> {
    return this.http.get<AiSettingsDto>(this.settingsUrl);
  }

  // apiKey empty keeps the key already in use.
  save(provider: string, model: string, apiKey: string): Observable<AiSettingsDto> {
    return this.http.put<AiSettingsDto>(this.settingsUrl, { provider, model, apiKey: apiKey === '' ? null : apiKey });
  }

  reset(): Observable<AiSettingsDto> {
    return this.http.delete<AiSettingsDto>(this.settingsUrl);
  }

  testConnection(): Observable<AiConnectionTestDto> {
    return this.http.post<AiConnectionTestDto>(`${this.settingsUrl}/test`, null);
  }
}
