import { HttpErrorResponse } from '@angular/common/http';
import { Component, OnInit, inject, signal } from '@angular/core';
import { AiConnectionTestDto, AiSettingsApiService, AiSettingsDto } from './ai-settings.service';

const LOAD_ERROR = 'Unable to load the AI settings.';
const SAVE_ERROR = 'The settings could not be saved.';
const TEST_ERROR = 'The connection test could not be run.';

@Component({
  selector: 'app-ai-settings-card',
  templateUrl: './ai-settings-card.html',
  styleUrl: './ai-settings-card.css',
})
export class AiSettingsCard implements OnInit {
  private readonly api = inject(AiSettingsApiService);

  protected readonly settings = signal<AiSettingsDto | null>(null);
  protected readonly provider = signal('Fake');
  protected readonly model = signal('');
  // Write-only: filled by the admin, cleared after saving, never filled from the server.
  protected readonly apiKey = signal('');

  protected readonly isBusy = signal(false);
  protected readonly errorMessage = signal<string | null>(null);
  protected readonly successMessage = signal<string | null>(null);
  protected readonly testResult = signal<AiConnectionTestDto | null>(null);

  ngOnInit(): void {
    this.api.get().subscribe({
      next: (settings) => this.show(settings),
      error: () => this.errorMessage.set(LOAD_ERROR),
    });
  }

  protected onProvider(event: Event): void {
    this.provider.set((event.target as HTMLSelectElement).value);
  }

  protected onModel(event: Event): void {
    this.model.set((event.target as HTMLInputElement).value);
  }

  protected onKey(event: Event): void {
    this.apiKey.set((event.target as HTMLInputElement).value);
  }

  protected save(): void {
    this.run(this.api.save(this.provider(), this.model().trim(), this.apiKey().trim()), 'Settings saved.', SAVE_ERROR);
  }

  protected reset(): void {
    this.run(this.api.reset(), 'Saved settings removed: the configured values apply again.', SAVE_ERROR);
  }

  protected test(): void {
    this.isBusy.set(true);
    this.errorMessage.set(null);
    this.successMessage.set(null);
    this.testResult.set(null);

    this.api.testConnection().subscribe({
      next: (result) => {
        this.testResult.set(result);
        this.isBusy.set(false);
      },
      error: () => {
        this.errorMessage.set(TEST_ERROR);
        this.isBusy.set(false);
      },
    });
  }

  private run(call: ReturnType<AiSettingsApiService['save']>, success: string, fallbackError: string): void {
    this.isBusy.set(true);
    this.errorMessage.set(null);
    this.successMessage.set(null);
    this.testResult.set(null);

    call.subscribe({
      next: (settings) => {
        this.show(settings);
        this.successMessage.set(success);
        this.isBusy.set(false);
      },
      error: (error: HttpErrorResponse) => {
        // The API explains a refusal in the title of its ProblemDetails (malformed key, missing key…).
        this.errorMessage.set(typeof error.error?.title === 'string' ? error.error.title : fallbackError);
        this.isBusy.set(false);
      },
    });
  }

  private show(settings: AiSettingsDto): void {
    this.settings.set(settings);
    this.provider.set(settings.provider);
    this.model.set(settings.model);
    this.apiKey.set('');
  }
}
