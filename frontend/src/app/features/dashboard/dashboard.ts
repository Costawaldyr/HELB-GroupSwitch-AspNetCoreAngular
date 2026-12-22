import { DatePipe } from '@angular/common';
import { Component, DestroyRef, OnInit, computed, effect, inject, signal } from '@angular/core';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { RouterLink } from '@angular/router';
import { catchError, forkJoin, of } from 'rxjs';
import { APP_PATHS } from '../../core/app-paths';
import { USER_ROLE } from '../../core/auth/auth.models';
import { AuthService } from '../../core/auth/auth.service';
import { ChangeRequestDto, ChangeRequestsService } from '../../core/requests/change-requests.service';
import { RealtimeService } from '../../core/realtime/realtime.service';
import { ChangeRequestStore, ChangeRequestView } from '../../core/requests/change-request-store';
import {
  MyAssignmentDto,
  StudentApiService,
  requestStatusClass,
  requestStatusLabel,
} from '../../core/student/student-api.service';
import { academicWeekOf } from '../hyperplanning/academic-week';
import { HyperplanningService } from '../hyperplanning/hyperplanning.service';
import { mondayOf } from '../hyperplanning/hyperplanning.weeks';
import { toScheduledSessions } from '../hyperplanning/schedule.mapper';
import { StudentGroup, StudyBlock } from '../groups/groups.models';
import { GroupsService } from '../groups/groups.service';
import { StudentsService } from '../students/students.service';
import { SwapProposalDto, SwapsService } from '../swaps/swaps.service';

const LOAD_ERROR = 'Some statistics are not available at the moment.';
const STUDENT_LOAD_ERROR = 'Your information is not available at the moment.';
const RECENT_REQUESTS_COUNT = 5;
const UPCOMING_CLASSES_COUNT = 6;
const PENDING_STATUS = 'Pending';
const SUNDAY = 0;
const SUNDAY_AS_LAST_DAY = 7;

interface UpcomingClass {
  readonly date: Date;
  readonly startTime: string;
  readonly endTime: string;
  readonly title: string;
  readonly blockName: string;
  readonly groupName: string;
}

// A pending request whose requested group has a confirmed overlap (computed by the backend, never the AI).
interface ScheduleConflict {
  readonly changeRequestId: number;
  readonly studentName: string;
  readonly blockName: string;
  readonly overlapCount: number;
}

interface BlockOverview {
  readonly block: StudyBlock;
  readonly groups: readonly StudentGroup[];
  readonly studentCount: number;
  readonly totalCapacity: number;
  readonly pendingRequests: number;
  readonly swapCycles: number;
  readonly fullGroups: number;
}

// "IODA B1" -> "IODA"; names without a trailing year token stay as they are.
const YEAR_TOKEN = /\s+(?:B\d+|M\d+|\d+T?|Module\s*\d+)$/i;

function familyOf(blockName: string): string {
  return blockName.replace(YEAR_TOKEN, '').trim() || blockName;
}

function isToday(date: Date, today: Date): boolean {
  return date.toDateString() === today.toDateString();
}

function sameName(first: string, second: string): boolean {
  return first.trim().toLowerCase() === second.trim().toLowerCase();
}

@Component({
  selector: 'app-dashboard',
  imports: [DatePipe, RouterLink],
  templateUrl: './dashboard.html',
  styleUrl: './dashboard.css',
})
export class Dashboard implements OnInit {
  private readonly authService = inject(AuthService);
  private readonly studentsService = inject(StudentsService);
  private readonly groupsService = inject(GroupsService);
  private readonly requestStore = inject(ChangeRequestStore);
  private readonly changeRequestsService = inject(ChangeRequestsService);
  private readonly studentApi = inject(StudentApiService);
  private readonly swapsService = inject(SwapsService);
  private readonly hyperplanningService = inject(HyperplanningService);
  private readonly realtime = inject(RealtimeService);
  private readonly destroyRef = inject(DestroyRef);

  protected readonly paths = APP_PATHS;
  protected readonly firstName = computed(() => this.authService.session()?.firstName ?? '');
  protected readonly isAdmin = computed(() => this.authService.session()?.role === USER_ROLE.Admin);

  protected readonly studentCount = signal<number | null>(null);
  protected readonly blocks = signal<StudyBlock[]>([]);
  protected readonly groups = signal<StudentGroup[]>([]);
  protected readonly selectedBlockId = signal<number | null>(null);
  protected readonly errorMessage = signal<string | null>(null);

  // Admin side. null means the proposals could not be read (unknown), not zero.
  protected readonly swapProposals = signal<readonly SwapProposalDto[] | null>(null);
  protected readonly pendingRequestCount = this.requestStore.count;
  protected readonly recentRequests = computed(() => this.requestStore.pending().slice(0, RECENT_REQUESTS_COUNT));
  protected readonly pendingToday = computed(() => {
    const today = new Date();
    return this.requestStore.pending().filter((request) => isToday(new Date(request.createdAtUtc), today)).length;
  });
  protected readonly swapCycleCount = computed(() => this.swapProposals()?.length ?? null);
  protected readonly swapStudentCount = computed(
    () => this.swapProposals()?.reduce((total, proposal) => total + proposal.steps.length, 0) ?? null,
  );
  protected readonly firstProposal = computed(() => this.swapProposals()?.[0] ?? null);

  // null means not computed yet (unknown, not conflict-free). Computed the same way as "Analyze all requests".
  protected readonly scheduleConflicts = signal<readonly ScheduleConflict[] | null>(null);
  protected readonly scheduleConflictCount = computed(() => this.scheduleConflicts()?.length ?? null);
  private lastCheckedRequestIds: string | null = null;

  // Student side.
  protected readonly myAssignments = signal<readonly MyAssignmentDto[]>([]);
  protected readonly myRequests = signal<readonly ChangeRequestDto[]>([]);
  protected readonly isStudentLoaded = signal(false);
  private readonly groupNames = signal<ReadonlyMap<number, string>>(new Map());
  // null when no block timetable could be read: the week is unknown, not empty.
  protected readonly weekClasses = signal<readonly UpcomingClass[] | null>(null);
  protected readonly myPendingCount = computed(
    () => this.myRequests().filter((request) => request.status === PENDING_STATUS).length,
  );
  protected readonly latestRequest = computed(() => {
    const requests = this.myRequests();
    if (requests.length === 0) {
      return null;
    }
    return requests.reduce((latest, request) => (request.createdAtUtc > latest.createdAtUtc ? request : latest));
  });
  protected readonly upcomingClasses = computed(() => {
    const classes = this.weekClasses();
    if (classes === null) {
      return [];
    }
    const startOfToday = new Date();
    startOfToday.setHours(0, 0, 0, 0);
    return classes.filter((item) => item.date >= startOfToday).slice(0, UPCOMING_CLASSES_COUNT);
  });
  protected readonly blockSummary = computed(() =>
    this.myAssignments()
      .map((assignment) => `${assignment.studyBlockName} · ${assignment.groupName}`)
      .join(' and '),
  );

  protected readonly visibleGroups = computed(() => {
    const blockId = this.selectedBlockId();
    return blockId === null ? this.groups() : this.groups().filter(group => group.studyBlockId === blockId);
  });

  // Blocks overview: blocks sharing a programme name (IODA B1, IODA B2, IODA B3) are shown together.
  protected readonly selectedFamily = signal<string | null>(null);
  protected readonly families = computed(() => {
    const studentsByBlock = new Map<number, number>();
    for (const group of this.groups()) {
      if (group.studyBlockId === null) {
        continue;
      }
      studentsByBlock.set(group.studyBlockId, (studentsByBlock.get(group.studyBlockId) ?? 0) + group.assignedCount);
    }

    const studentsByFamily = new Map<string, number>();
    for (const block of this.blocks().filter((candidate) => studentsByBlock.has(candidate.id))) {
      const family = familyOf(block.name);
      studentsByFamily.set(family, (studentsByFamily.get(family) ?? 0) + (studentsByBlock.get(block.id) ?? 0));
    }

    // The programmes with the most students come first, so the default view is never an empty one.
    return [...studentsByFamily.keys()].sort(
      (first, second) =>
        (studentsByFamily.get(second) ?? 0) - (studentsByFamily.get(first) ?? 0) || first.localeCompare(second),
    );
  });
  protected readonly activeFamily = computed(() => this.selectedFamily() ?? this.families()[0] ?? null);
  protected readonly blockOverviews = computed<readonly BlockOverview[]>(() => {
    const family = this.activeFamily();
    if (family === null) {
      return [];
    }

    const pending = this.requestStore.pending();
    const cycles = this.swapProposals() ?? [];

    return this.blocks()
      .filter((block) => familyOf(block.name) === family)
      .sort((first, second) => first.name.localeCompare(second.name))
      .map((block) => {
        const groups = this.groups().filter((group) => group.studyBlockId === block.id);
        return {
          block,
          groups,
          studentCount: groups.reduce((total, group) => total + group.assignedCount, 0),
          totalCapacity: groups.reduce((total, group) => total + (group.capacity ?? 0), 0),
          pendingRequests: pending.filter((request) => request.blockName === block.name).length,
          swapCycles: cycles.filter((cycle) => cycle.studyBlockId === block.id).length,
          fullGroups: groups.filter((group) => this.isFull(group)).length,
        };
      });
  });

  protected selectFamily(event: Event): void {
    this.selectedFamily.set((event.target as HTMLSelectElement).value);
  }

  protected readonly statusLabel = requestStatusLabel;
  protected readonly statusClass = requestStatusClass;

  protected capacityPercentFor(group: StudentGroup): number {
    return group.capacity === null || group.capacity <= 0
      ? 0
      : Math.min(100, (group.assignedCount / group.capacity) * 100);
  }

  protected isFull(group: StudentGroup): boolean {
    return group.capacity !== null && group.assignedCount >= group.capacity;
  }

  protected isAlmostFull(group: StudentGroup): boolean {
    return !this.isFull(group) && this.capacityPercentFor(group) >= 90;
  }

  protected selectBlock(event: Event): void {
    const value = (event.target as HTMLSelectElement).value;
    this.selectedBlockId.set(value === '' ? null : Number(value));
  }

  protected groupNameOf(groupId: number): string {
    return this.groupNames().get(groupId) ?? `#${groupId}`;
  }

  protected blockNameOf(studyBlockId: number): string {
    return this.myAssignments().find((assignment) => assignment.studyBlockId === studyBlockId)?.studyBlockName
      ?? `#${studyBlockId}`;
  }

  constructor() {
    // Re-checks whenever the pending list changes (refresh, realtime update, decision taken).
    effect(() => {
      const pending = this.requestStore.pending();
      if (!this.isAdmin()) {
        return;
      }
      this.loadScheduleConflicts(pending);
    });
  }

  ngOnInit(): void {
    if (!this.isAdmin()) {
      this.loadStudentDashboard();
      this.realtime.refreshOnChange(this.destroyRef, () => this.loadStudentDashboard());
      return;
    }

    this.requestStore.refresh();
    this.loadSwapProposals();
    this.loadAdminOverview();
    this.realtime.refreshOnChange(this.destroyRef, () => {
      this.loadSwapProposals();
      this.loadAdminOverview();
    });
  }

  private loadAdminOverview(): void {
    forkJoin({
      students: this.studentsService.getPage({ page: 1, pageSize: 1 }),
      blocks: this.groupsService.getBlocks(),
    }).subscribe({
      next: ({ students, blocks }) => {
        this.studentCount.set(students.totalCount);
        this.blocks.set(blocks);
        if (blocks.length === 0) return;
        const currentId = this.selectedBlockId();
        if (currentId === null || !blocks.some((block) => block.id === currentId)) {
          this.selectedBlockId.set(blocks[0].id);
        }
        forkJoin(blocks.map(block => this.groupsService.getGroups(block.id))).subscribe({
          next: groupsByBlock => this.groups.set(groupsByBlock.flat()),
          error: () => this.errorMessage.set(LOAD_ERROR),
        });
      },
      error: () => this.errorMessage.set(LOAD_ERROR),
    });
  }

  private loadSwapProposals(): void {
    this.swapsService.getProposals().subscribe({
      next: (proposals) => this.swapProposals.set(proposals),
      error: () => this.swapProposals.set(null),
    });
  }

  // The requested group's overlap count, computed by the backend from validated timetables. Never the AI.
  private loadScheduleConflicts(pending: readonly ChangeRequestView[]): void {
    const requestIds = pending.map((request) => request.id).join(',');
    if (requestIds === this.lastCheckedRequestIds) {
      return;
    }
    this.lastCheckedRequestIds = requestIds;

    if (pending.length === 0) {
      this.scheduleConflicts.set([]);
      return;
    }

    forkJoin(
      pending.map((request) =>
        this.changeRequestsService.checkTimetable(request.id).pipe(catchError(() => of(null))),
      ),
    ).subscribe((results) => {
      if (results.every((result) => result === null)) {
        this.scheduleConflicts.set(null);
        return;
      }

      const conflicts: ScheduleConflict[] = [];
      results.forEach((result, index) => {
        if (result === null || result.target.check.status === 'Unknown' || result.target.check.overlapCount === 0) {
          return;
        }
        const request = pending[index];
        conflicts.push({
          changeRequestId: request.id,
          studentName: request.studentName,
          blockName: request.blockName,
          overlapCount: result.target.check.overlapCount,
        });
      });
      this.scheduleConflicts.set(conflicts);
    });
  }

  private loadStudentDashboard(): void {
    forkJoin({
      assignments: this.studentApi.getAssignments(),
      requests: this.studentApi.getRequests(),
    }).subscribe({
      next: ({ assignments, requests }) => {
        this.myAssignments.set(assignments);
        this.myRequests.set(requests);
        this.isStudentLoaded.set(true);
        this.loadGroupNames(assignments);
        this.loadWeekClasses(assignments);
      },
      error: () => this.errorMessage.set(STUDENT_LOAD_ERROR),
    });
  }

  private loadGroupNames(assignments: readonly MyAssignmentDto[]): void {
    if (assignments.length === 0) {
      return;
    }

    forkJoin(assignments.map((assignment) => this.studentApi.getGroupsOfBlock(assignment.studyBlockId))).subscribe({
      next: (groupsPerBlock) => {
        const names = new Map<number, string>();
        for (const group of groupsPerBlock.flat()) {
          names.set(group.id, group.name);
        }
        this.groupNames.set(names);
      },
      error: () => this.groupNames.set(new Map()),
    });
  }

  // Same source as the schedule page: one request per block, a missing block is unknown, not empty.
  private loadWeekClasses(assignments: readonly MyAssignmentDto[]): void {
    if (assignments.length === 0) {
      this.weekClasses.set([]);
      return;
    }

    const monday = mondayOf(new Date());
    const week = academicWeekOf(monday);

    forkJoin(
      assignments.map((assignment) =>
        this.hyperplanningService
          .getSchedule({ group: assignment.studyBlockName, firstWeek: week, lastWeek: week })
          .pipe(catchError(() => of(null))),
      ),
    ).subscribe((responses) => {
      if (responses.every((response) => response === null)) {
        this.weekClasses.set(null);
        return;
      }

      const classes = responses.flatMap((response, index) => {
        if (response === null) {
          return [];
        }
        const assignment = assignments[index];
        return toScheduledSessions(response)
          .filter((session) => session.subGroupName === null || sameName(session.subGroupName, assignment.groupName))
          .map((session): UpcomingClass => {
            const daysFromMonday = (session.dayOfWeek === SUNDAY ? SUNDAY_AS_LAST_DAY : session.dayOfWeek) - 1;
            return {
              date: this.dayOfWeek(monday, daysFromMonday),
              startTime: session.startTime,
              endTime: session.endTime,
              title: session.title,
              blockName: assignment.studyBlockName,
              groupName: assignment.groupName,
            };
          });
      });

      classes.sort((first, second) => first.date.getTime() - second.date.getTime() || first.startTime.localeCompare(second.startTime));
      this.weekClasses.set(classes);
    });
  }

  private dayOfWeek(monday: Date, daysFromMonday: number): Date {
    return new Date(monday.getFullYear(), monday.getMonth(), monday.getDate() + daysFromMonday);
  }

  protected readonly weekClassCount = computed(() => this.weekClasses()?.length ?? null);
}
