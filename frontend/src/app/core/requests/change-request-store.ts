import { Injectable, computed, inject, signal } from '@angular/core';
import { Observable, Subscription, catchError, forkJoin, map, of, switchMap, tap } from 'rxjs';
import { GroupsService } from '../../features/groups/groups.service';
import { StudentsService } from '../../features/students/students.service';
import { RealtimeService } from '../realtime/realtime.service';
import { ChangeRequestDto, ChangeRequestsService } from './change-requests.service';

const REFRESH_DELAY_MS = 30_000;
const LOAD_ERROR = 'Unable to load requests.';

// A pending request with the names the screens need (the API only returns identifiers).
export interface ChangeRequestView extends ChangeRequestDto {
  readonly studentName: string;
  readonly studentInitials: string;
  readonly studentNumber: string;
  readonly blockName: string;
  readonly fromGroupName: string;
  readonly toGroupName: string;
}

interface StudentIdentity {
  readonly name: string;
  readonly initials: string;
  readonly number: string;
}

// One shared list of pending requests for the bell, the sidebar badge, the dashboard and the requests pages.
// It refreshes when the SignalR hub reports a change, and every 30 s as a safety net.
@Injectable({ providedIn: 'root' })
export class ChangeRequestStore {
  private readonly changeRequestsService = inject(ChangeRequestsService);
  private readonly studentsService = inject(StudentsService);
  private readonly groupsService = inject(GroupsService);
  private readonly realtime = inject(RealtimeService);

  private readonly students = new Map<number, StudentIdentity>();
  private timerId: number | null = null;
  private realtimeSubscription: Subscription | null = null;

  readonly pending = signal<ChangeRequestView[]>([]);
  readonly errorMessage = signal<string | null>(null);
  readonly hasLoaded = signal(false);
  readonly isRefreshing = signal(false);
  readonly count = computed(() => this.pending().length);

  start(): void {
    if (this.timerId !== null) {
      return;
    }

    this.refresh();
    this.realtimeSubscription = this.realtime.requestsChanged$.subscribe(() => this.refresh());
    this.timerId = window.setInterval(() => this.refresh(), REFRESH_DELAY_MS);
  }

  stop(): void {
    if (this.timerId !== null) {
      window.clearInterval(this.timerId);
      this.timerId = null;
    }
    this.realtimeSubscription?.unsubscribe();
    this.realtimeSubscription = null;
    this.pending.set([]);
    this.hasLoaded.set(false);
  }

  refresh(): void {
    this.isRefreshing.set(true);
    this.changeRequestsService
      .getPending()
      .pipe(switchMap((requests) => this.withNames(requests)))
      .subscribe({
        next: (views) => {
          this.pending.set(views);
          this.errorMessage.set(null);
          this.hasLoaded.set(true);
          this.isRefreshing.set(false);
        },
        error: () => {
          this.errorMessage.set(LOAD_ERROR);
          this.hasLoaded.set(true);
          this.isRefreshing.set(false);
        },
      });
  }

  approve(id: number): Observable<void> {
    return this.changeRequestsService.approve(id).pipe(tap(() => this.refresh()));
  }

  reject(id: number): Observable<void> {
    return this.changeRequestsService.reject(id).pipe(tap(() => this.refresh()));
  }

  private withNames(requests: ChangeRequestDto[]): Observable<ChangeRequestView[]> {
    if (requests.length === 0) {
      return of([]);
    }

    const blockIds = [...new Set(requests.map((request) => request.studyBlockId))];
    const unknownStudentIds = [...new Set(requests.map((request) => request.studentId))].filter(
      (id) => !this.students.has(id),
    );

    return forkJoin({
      blocks: this.groupsService.getBlocks().pipe(catchError(() => of([]))),
      groups: forkJoin(
        blockIds.map((id) => this.groupsService.getGroups(id).pipe(catchError(() => of([])))),
      ),
      students: unknownStudentIds.length === 0
        ? of([])
        : forkJoin(unknownStudentIds.map((id) => this.loadStudent(id))),
    }).pipe(
      map(({ blocks, groups }) => {
        const blockNames = new Map(blocks.map((block) => [block.id, block.name]));
        const groupNames = new Map(groups.flat().map((group) => [group.id, group.name]));

        return requests.map((request) => this.toView(request, blockNames, groupNames));
      }),
    );
  }

  private loadStudent(id: number): Observable<void> {
    return this.studentsService.getById(id).pipe(
      tap((student) =>
        this.students.set(id, {
          name: `${student.firstName} ${student.lastName}`,
          initials: `${student.firstName.charAt(0)}${student.lastName.charAt(0)}`.toUpperCase(),
          number: student.studentNumber,
        }),
      ),
      map(() => undefined),
      catchError(() => of(undefined)),
    );
  }

  private toView(
    request: ChangeRequestDto,
    blockNames: Map<number, string>,
    groupNames: Map<number, string>,
  ): ChangeRequestView {
    const student = this.students.get(request.studentId);

    return {
      ...request,
      studentName: student?.name ?? `Student #${request.studentId}`,
      studentInitials: student?.initials ?? '?',
      studentNumber: student?.number ?? '',
      blockName: blockNames.get(request.studyBlockId) ?? `Block #${request.studyBlockId}`,
      fromGroupName: groupNames.get(request.fromGroupId) ?? `Group #${request.fromGroupId}`,
      toGroupName: groupNames.get(request.toGroupId) ?? `Group #${request.toGroupId}`,
    };
  }
}
