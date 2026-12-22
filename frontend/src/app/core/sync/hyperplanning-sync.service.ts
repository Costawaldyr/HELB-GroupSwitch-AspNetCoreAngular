import { HttpErrorResponse, HttpStatusCode } from '@angular/common/http';
import { Injectable, computed, inject, signal } from '@angular/core';
import { HyperplanningService } from '../../features/hyperplanning/hyperplanning.service';
import { ImportDetailsDto, ImportRunDto } from '../../features/hyperplanning/hyperplanning.models';

export type SyncState = 'idle' | 'running' | 'success' | 'partial' | 'failed';

export interface SyncSummary {
  readonly state: SyncState;
  readonly message: string;
}

const RUNNING_STATUS = 'Running';

// Shared by the navbar button and the sidebar card so both show the same import.
@Injectable({ providedIn: 'root' })
export class HyperplanningSyncService {
  private readonly hyperplanning = inject(HyperplanningService);

  readonly state = signal<SyncState>('idle');
  readonly message = signal('No synchronization has been started in this session.');
  readonly isRunning = computed(() => this.state() === 'running');

  start(): void {
    if (this.isRunning()) {
      return;
    }

    this.state.set('running');
    this.message.set('Importing all of Hyperplanning…');

    this.hyperplanning.startFullImport().subscribe({
      next: (run) => this.follow(run),
      error: (error: HttpErrorResponse) => this.fail(this.startErrorMessage(error)),
    });
  }

  private follow(run: ImportRunDto): void {
    this.hyperplanning.pollImport(run.id).subscribe({
      next: (details) => this.show(details),
      error: () => this.fail('Import tracking was interrupted. Check the Hyperplanning schedules page.'),
    });
  }

  private show(details: ImportDetailsDto): void {
    const { status, groupsImported, sessionsImported, successfulWeeks, rejectedWeeks } = details.run;

    if (status === RUNNING_STATUS) {
      this.message.set(`Import in progress: ${successfulWeeks} weeks saved…`);
      return;
    }

    const summary = `${groupsImported} groups, ${sessionsImported} sessions, ${successfulWeeks} weeks validated`;

    if (status === 'Finished') {
      this.state.set('success');
      this.message.set(`Import finished: ${summary}.`);
    } else if (status === 'PartiallyCompleted') {
      this.state.set('partial');
      this.message.set(`Partial import: ${summary}, ${rejectedWeeks} weeks rejected.`);
    } else {
      this.fail(`Import ${status}. ${rejectedWeeks} weeks rejected; existing schedules are preserved.`);
    }
  }

  private fail(message: string): void {
    this.state.set('failed');
    this.message.set(message);
  }

  private startErrorMessage(error: HttpErrorResponse): string {
    if (error.status === 0) {
      return 'API unreachable: the import could not be started.';
    }
    if (error.status === HttpStatusCode.Conflict) {
      return 'An import is already running. Wait before starting another one.';
    }
    if (error.status === HttpStatusCode.Forbidden || error.status === HttpStatusCode.Unauthorized) {
      return 'Only a signed-in administrator can start the synchronization.';
    }
    return 'Unable to start the Hyperplanning import.';
  }
}
