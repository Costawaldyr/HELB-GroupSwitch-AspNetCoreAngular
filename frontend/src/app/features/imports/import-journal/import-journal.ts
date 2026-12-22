import { DatePipe } from '@angular/common';
import { HttpErrorResponse, HttpStatusCode } from '@angular/common/http';
import { Component, DestroyRef, OnInit, computed, inject, signal } from '@angular/core';
import { RealtimeService } from '../../../core/realtime/realtime.service';
import { ImportDetailsDto, ImportRunDto, ImportStatus } from '../../hyperplanning/hyperplanning.models';
import { HyperplanningService } from '../../hyperplanning/hyperplanning.service';

const REFRESH_DELAY_MS = 5000;
const MILLISECONDS_PER_SECOND = 1000;
const SECONDS_PER_MINUTE = 60;
const RUNNING_STATUS: ImportStatus = 'Running';

const STATUS_LABELS: Record<ImportStatus, string> = {
  Running: 'Running',
  Finished: 'Finished',
  PartiallyCompleted: 'Partial',
  Failed: 'Failed',
  Cancelled: 'Cancelled',
  Interrupted: 'Interrupted',
};

const STATUS_PILLS: Record<ImportStatus, string> = {
  Running: 'pill-blue',
  Finished: 'pill-green',
  PartiallyCompleted: 'pill-amber',
  Failed: 'pill-red',
  Cancelled: 'pill-amber',
  Interrupted: 'pill-red',
};

@Component({
  selector: 'app-import-journal',
  imports: [DatePipe],
  templateUrl: './import-journal.html',
  styleUrl: './import-journal.css',
})
export class ImportJournal implements OnInit {
  private readonly hyperplanning = inject(HyperplanningService);
  private readonly destroyRef = inject(DestroyRef);
  private readonly realtime = inject(RealtimeService);

  protected readonly runs = signal<ImportRunDto[]>([]);
  protected readonly details = signal<ImportDetailsDto | null>(null);
  protected readonly selectedRunId = signal<number | null>(null);
  protected readonly isLoading = signal(false);
  protected readonly errorMessage = signal<string | null>(null);

  protected readonly hasRunningImport = computed(() =>
    this.runs().some((run) => run.status === RUNNING_STATUS),
  );

  ngOnInit(): void {
    this.loadRuns();
    this.realtime.refreshOnChange(this.destroyRef, () => this.loadRuns());

    // While an import runs, the list and the open journal refresh by themselves.
    const timer = window.setInterval(() => {
      if (this.hasRunningImport()) {
        this.loadRuns();
      }
    }, REFRESH_DELAY_MS);
    this.destroyRef.onDestroy(() => window.clearInterval(timer));
  }

  protected loadRuns(): void {
    this.isLoading.set(true);

    this.hyperplanning.getLatestImports().subscribe({
      next: (runs) => {
        this.runs.set(runs);
        this.errorMessage.set(null);
        this.isLoading.set(false);

        const selectedId = this.selectedRunId();
        if (selectedId !== null) {
          this.loadDetails(selectedId);
        }
      },
      error: (error: HttpErrorResponse) => {
        this.errorMessage.set(this.toErrorMessage(error));
        this.isLoading.set(false);
      },
    });
  }

  protected select(run: ImportRunDto): void {
    this.selectedRunId.set(run.id);
    this.loadDetails(run.id);
  }

  protected cancel(run: ImportRunDto): void {
    this.hyperplanning.cancelImport(run.id).subscribe({
      next: () => this.loadRuns(),
      error: (error: HttpErrorResponse) =>
        this.errorMessage.set(
          error.status === HttpStatusCode.Conflict
            ? 'This import is no longer running.'
            : this.toErrorMessage(error),
        ),
    });
  }

  protected statusLabel(status: ImportStatus): string {
    return STATUS_LABELS[status];
  }

  protected statusPill(status: ImportStatus): string {
    return STATUS_PILLS[status];
  }

  protected isRunning(run: ImportRunDto): boolean {
    return run.status === RUNNING_STATUS;
  }

  protected scopeOf(run: ImportRunDto): string {
    const group = run.requestedGroupName ?? 'All cohorts';
    const weeks = run.firstWeek !== null && run.lastWeek !== null
      ? `weeks ${run.firstWeek} to ${run.lastWeek}`
      : 'unknown weeks';

    return `${group} · ${weeks}`;
  }

  protected durationOf(run: ImportRunDto): string {
    const start = new Date(run.startedAt).getTime();
    const end = run.finishedAt === null ? Date.now() : new Date(run.finishedAt).getTime();
    const totalSeconds = Math.max(0, Math.round((end - start) / MILLISECONDS_PER_SECOND));
    const minutes = Math.floor(totalSeconds / SECONDS_PER_MINUTE);
    const seconds = totalSeconds % SECONDS_PER_MINUTE;

    return minutes > 0 ? `${minutes} min ${seconds} s` : `${seconds} s`;
  }

  private loadDetails(id: number): void {
    this.hyperplanning.getImport(id).subscribe({
      next: (details) => this.details.set(details),
      error: (error: HttpErrorResponse) => this.errorMessage.set(this.toErrorMessage(error)),
    });
  }

  private toErrorMessage(error: HttpErrorResponse): string {
    if (error.status === 0) {
      return 'API unreachable: the import log could not be read.';
    }
    if (error.status === HttpStatusCode.Forbidden || error.status === HttpStatusCode.Unauthorized) {
      return 'Only a signed-in administrator can view the import log.';
    }
    return 'Unable to load the import log.';
  }
}
