import { HttpErrorResponse } from '@angular/common/http';
import { DestroyRef, Component, OnInit, computed, inject, signal } from '@angular/core';
import { RealtimeService } from '../../core/realtime/realtime.service';
import { Subscription, TimeoutError, switchMap } from 'rxjs';
import { academicWeekOf } from './academic-week';
import {
  ImportDetailsDto,
  ImportRunDto,
  ImportStatus,
  ScheduledSession,
} from './hyperplanning.models';
import { HyperplanningService } from './hyperplanning.service';
import { addWeeks, formatWeekRange, mondayOf } from './hyperplanning.weeks';
import { toScheduledSessions } from './schedule.mapper';
import { Timetable } from './timetable/timetable';

const FIRST_INDEX = 0;
const ONE_WEEK = 1;
const NO_SESSIONS = 0;
const NO_ERROR = '';
const NOT_FOUND_STATUS = 404;
const DEFAULT_IMPORT_FIRST_WEEK = 1;
const DEFAULT_IMPORT_LAST_WEEK = 20;
const MIN_WEEK = 1;
const MAX_WEEK = 55;
const LOADABLE_IMPORT_STATUSES: readonly ImportStatus[] = ['Finished', 'PartiallyCompleted'];
const LOAD_GROUPS_ERROR = 'Unable to load groups.';
const LOAD_SCHEDULE_ERROR = 'Unable to load the schedule for this week.';
const NOT_IMPORTED_MESSAGE =
  'This group is not imported for this week yet. Click "Import schedule".';
const IMPORT_ERROR = 'The import failed.';
const IMPORT_TIMEOUT_MESSAGE =
  'The import is taking too long. It may still be running on the server.';

function serverMessageOf(error: HttpErrorResponse): string {
  return typeof error.error === 'string' ? error.error : (error.error?.title ?? error.message);
}

function describeScheduleError(error: HttpErrorResponse): string {
  if (error.status === NOT_FOUND_STATUS) {
    return NOT_IMPORTED_MESSAGE;
  }

  return `${LOAD_SCHEDULE_ERROR} (HTTP ${error.status}) ${serverMessageOf(error)}`;
}

function describeImportError(error: unknown): string {
  if (error instanceof TimeoutError) {
    return `${IMPORT_ERROR} ${IMPORT_TIMEOUT_MESSAGE}`;
  }

  if (error instanceof HttpErrorResponse) {
    return `${IMPORT_ERROR} (HTTP ${error.status}) ${serverMessageOf(error)}`;
  }

  return IMPORT_ERROR;
}

@Component({
  selector: 'app-hyperplanning',
  imports: [Timetable],
  templateUrl: './hyperplanning.html',
  styleUrl: './hyperplanning.css',
})
export class Hyperplanning implements OnInit {
  private readonly realtime = inject(RealtimeService);
  private readonly destroyRef = inject(DestroyRef);
  private readonly hyperplanningService = inject(HyperplanningService);
  private scheduleRequest?: Subscription;
  private importRequest?: Subscription;

  protected readonly groups = signal<readonly string[]>([]);
  protected readonly selectedGroup = signal('');
  protected readonly weekStart = signal(mondayOf(new Date()));
  protected readonly sessions = signal<readonly ScheduledSession[]>([]);
  protected readonly isLoading = signal(false);
  protected readonly isImporting = signal(false);
  protected readonly errorMessage = signal(NO_ERROR);
  protected readonly importDetails = signal<ImportDetailsDto | null>(null);

  protected readonly importFirstWeek = signal(DEFAULT_IMPORT_FIRST_WEEK);
  protected readonly importLastWeek = signal(DEFAULT_IMPORT_LAST_WEEK);
  protected readonly importRangeError = computed(() => {
    const first = this.importFirstWeek();
    const last = this.importLastWeek();

    if (!Number.isInteger(first) || !Number.isInteger(last) || first < MIN_WEEK || last > MAX_WEEK) {
      return `Weeks must be whole numbers between ${MIN_WEEK} and ${MAX_WEEK}.`;
    }

    return first > last ? 'The first week must not be after the last week.' : NO_ERROR;
  });

  protected readonly weekNumber = computed(() => academicWeekOf(this.weekStart()));
  protected readonly weekLabel = computed(() => formatWeekRange(this.weekStart()));
  protected readonly conflictCount = computed(
    () => this.sessions().filter((session) => session.hasConflict).length,
  );
  protected readonly hasSelection = computed(() => this.selectedGroup() !== '');
  protected readonly importProgress = computed(() => {
    const run = this.importDetails()?.run;
    const total =
      run?.firstWeek != null && run.lastWeek != null ? run.lastWeek - run.firstWeek + 1 : 1;
    const completed = run ? run.successfulWeeks + run.rejectedWeeks : 0;

    return { completed: Math.min(completed, total), total };
  });
  protected readonly latestImportMessage = computed(() => {
    const log = this.importDetails()?.log ?? [];

    return log.length > 0 ? log[log.length - 1].message : 'Connecting to Hyperplanning…';
  });
  protected readonly isEmpty = computed(
    () =>
      !this.isLoading() &&
      this.hasSelection() &&
      this.sessions().length === NO_SESSIONS &&
      this.errorMessage() === NO_ERROR,
  );

  ngOnInit(): void {
    this.realtime.refreshOnChange(this.destroyRef, () => { this.loadSchedule(); });
    this.hyperplanningService.getGroups().subscribe({
      next: (groupNames) => {
        this.groups.set(groupNames);
        this.selectGroup(groupNames[FIRST_INDEX] ?? '');
      },
      error: () => this.errorMessage.set(LOAD_GROUPS_ERROR),
    });
  }

  protected onGroupChange(group: string): void {
    this.selectGroup(group);
  }

  protected previousWeek(): void {
    this.moveToWeek(-ONE_WEEK);
  }

  protected nextWeek(): void {
    this.moveToWeek(ONE_WEEK);
  }

  protected goToCurrentWeek(): void {
    this.weekStart.set(mondayOf(new Date()));
    this.loadSchedule();
  }

  protected onImportWeekChange(target: 'first' | 'last', event: Event): void {
    const value = Number((event.target as HTMLInputElement).value);
    (target === 'first' ? this.importFirstWeek : this.importLastWeek).set(value);
  }

  protected importSchedule(): void {
    if (!this.hasSelection() || this.isImporting() || this.importRangeError() !== NO_ERROR) {
      return;
    }

    this.isImporting.set(true);
    this.errorMessage.set(NO_ERROR);
    this.importDetails.set(null);

    const query = {
      group: this.selectedGroup(),
      firstWeek: this.importFirstWeek(),
      lastWeek: this.importLastWeek(),
    };

    this.importRequest =this.hyperplanningService
      .startImport(query)
      .pipe(switchMap((run) => this.hyperplanningService.pollImport(run.id)))
      .subscribe({
        next: (details) => {
          this.importDetails.set(details);

          if (details.run.status !== 'Running') {
            this.onImportFinished(details.run);
          }
        },
        error: (error: unknown) => {
          this.isImporting.set(false);
          this.errorMessage.set(describeImportError(error));
        },
      });
  }

  private moveToWeek(weeks: number): void {
    this.weekStart.set(addWeeks(this.weekStart(), weeks));
    this.loadSchedule();
  }

  private selectGroup(group: string): void {
    this.selectedGroup.set(group);
    this.loadSchedule();
  }

  private onImportFinished(run: ImportRunDto): void {
    this.isImporting.set(false);

    if (LOADABLE_IMPORT_STATUSES.includes(run.status)) {
      this.loadSchedule();
      return;
    }

    this.errorMessage.set(`${IMPORT_ERROR} Status: ${run.status}.`);
  }

  private loadSchedule(): void {
    if (!this.hasSelection()) {
      return;
    }

    this.scheduleRequest?.unsubscribe();
    this.isLoading.set(true);
    this.errorMessage.set(NO_ERROR);

    const week = this.weekNumber();
    const query = { group: this.selectedGroup(), firstWeek: week, lastWeek: week };

    this.scheduleRequest = this.hyperplanningService.getSchedule(query).subscribe({
      next: (response) => {
        this.sessions.set(toScheduledSessions(response));
        this.isLoading.set(false);
      },
      error: (error: HttpErrorResponse) => {
        this.sessions.set([]);
        this.errorMessage.set(describeScheduleError(error));
        this.isLoading.set(false);
      },
    });
  }
}
