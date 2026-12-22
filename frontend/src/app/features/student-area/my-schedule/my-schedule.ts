import { Component, DestroyRef, OnInit, computed, inject, signal } from '@angular/core';
import { RealtimeService } from '../../../core/realtime/realtime.service';
import { catchError, forkJoin, of } from 'rxjs';
import {
  MyAssignmentDto,
  StudentApiService,
} from '../../../core/student/student-api.service';
import { academicWeekOf } from '../../hyperplanning/academic-week';
import { ScheduledSession } from '../../hyperplanning/hyperplanning.models';
import { HyperplanningService } from '../../hyperplanning/hyperplanning.service';
import { addWeeks, formatWeekRange, mondayOf } from '../../hyperplanning/hyperplanning.weeks';
import { toScheduledSessions } from '../../hyperplanning/schedule.mapper';
import { Timetable } from '../../hyperplanning/timetable/timetable';

const ONE_WEEK = 1;
const ALL_BLOCKS = 'all';
const LOAD_ERROR = 'Unable to load your assignments.';
const NOT_IMPORTED_NOTE = 'No timetable has been imported for this week yet.';

function sameName(first: string, second: string): boolean {
  return first.trim().toLowerCase() === second.trim().toLowerCase();
}

@Component({
  selector: 'app-my-schedule',
  imports: [Timetable],
  templateUrl: './my-schedule.html',
  styleUrl: './my-schedule.css',
})
export class MySchedule implements OnInit {
  private readonly studentApi = inject(StudentApiService);
  private readonly realtime = inject(RealtimeService);
  private readonly destroyRef = inject(DestroyRef);
  private readonly hyperplanningService = inject(HyperplanningService);

  protected readonly assignments = signal<readonly MyAssignmentDto[]>([]);
  // A block id as text, or ALL_BLOCKS to see every block of the student at once.
  protected readonly selectedBlock = signal<string>(ALL_BLOCKS);

  protected readonly weekStart = signal(mondayOf(new Date()));
  protected readonly sessions = signal<readonly ScheduledSession[]>([]);
  protected readonly isLoading = signal(false);
  protected readonly hasAssignments = signal(true);
  protected readonly errorMessage = signal<string | null>(null);
  protected readonly note = signal<string | null>(null);

  protected readonly isSingleBlock = computed(() => this.selectedBlock() !== ALL_BLOCKS);
  protected readonly weekNumber = computed(() => academicWeekOf(this.weekStart()));
  protected readonly weekLabel = computed(() => formatWeekRange(this.weekStart()));

  ngOnInit(): void {
    this.loadAssignments();
    this.realtime.refreshOnChange(this.destroyRef, () => this.loadAssignments());
  }

  private loadAssignments(): void {
    this.studentApi.getAssignments().subscribe({
      next: (assignments) => {
        this.assignments.set(assignments);
        this.hasAssignments.set(assignments.length > 0);
        this.loadSchedule();
      },
      error: () => this.errorMessage.set(LOAD_ERROR),
    });
  }

  protected onBlockChange(event: Event): void {
    this.selectedBlock.set((event.target as HTMLSelectElement).value);
    this.loadSchedule();
  }

  protected previousWeek(): void {
    this.weekStart.set(addWeeks(this.weekStart(), -ONE_WEEK));
    this.loadSchedule();
  }

  protected nextWeek(): void {
    this.weekStart.set(addWeeks(this.weekStart(), ONE_WEEK));
    this.loadSchedule();
  }

  protected goToCurrentWeek(): void {
    this.weekStart.set(mondayOf(new Date()));
    this.loadSchedule();
  }

  private selectedAssignment(): MyAssignmentDto | null {
    if (this.selectedBlock() === ALL_BLOCKS) {
      return null;
    }

    return this.assignments().find((assignment) => String(assignment.studyBlockId) === this.selectedBlock()) ?? null;
  }

  // One request per block shown. A block without imported timetable is reported, not hidden.
  private loadSchedule(): void {
    const shownAssignments = this.selectedAssignment() === null ? this.assignments() : [this.selectedAssignment()!];
    if (shownAssignments.length === 0) {
      this.sessions.set([]);
      return;
    }

    this.isLoading.set(true);
    this.note.set(null);
    const week = this.weekNumber();
    let missingBlocks = 0;

    forkJoin(
      shownAssignments.map((assignment) =>
        this.hyperplanningService
          .getSchedule({ group: assignment.studyBlockName, firstWeek: week, lastWeek: week })
          .pipe(
            catchError(() => {
              missingBlocks++;
              return of(null);
            }),
          ),
      ),
    ).subscribe((responses) => {
      const sessions = responses.flatMap((response, blockIndex) => {
        if (response === null) {
          return [];
        }
        const groupName = shownAssignments[blockIndex].groupName;
        return toScheduledSessions(response).filter((session) => this.isShown(session, groupName));
      });

      this.sessions.set(sessions.map((session, index) => ({ ...session, id: index })));
      this.note.set(missingBlocks > 0 ? NOT_IMPORTED_NOTE : null);
      this.isLoading.set(false);
    });
  }

  // Sessions of the whole promotion (no sub-group) are always shown.
  private isShown(session: ScheduledSession, groupName: string): boolean {
    return session.subGroupName === null || sameName(session.subGroupName, groupName);
  }
}
