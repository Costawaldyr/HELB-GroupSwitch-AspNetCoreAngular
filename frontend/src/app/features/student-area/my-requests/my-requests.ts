import { DatePipe } from '@angular/common';
import { Component, DestroyRef, OnInit, computed, inject, signal } from '@angular/core';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { RouterLink } from '@angular/router';
import { forkJoin } from 'rxjs';
import { RealtimeService } from '../../../core/realtime/realtime.service';
import { ChangeRequestDto } from '../../../core/requests/change-requests.service';
import {
  MyAssignmentDto,
  StudentApiService,
  requestStatusClass,
  requestStatusLabel,
} from '../../../core/student/student-api.service';
import { APP_PATHS } from '../../../core/app-paths';

const LOAD_ERROR = 'Unable to load your requests.';
const CANCEL_ERROR = 'Unable to cancel this request. It may already have been decided.';

@Component({
  selector: 'app-my-requests',
  imports: [DatePipe, RouterLink],
  templateUrl: './my-requests.html',
  styleUrl: './my-requests.css',
})
export class MyRequests implements OnInit {
  private readonly studentApi = inject(StudentApiService);
  private readonly realtime = inject(RealtimeService);
  private readonly destroyRef = inject(DestroyRef);

  protected readonly assignments = signal<readonly MyAssignmentDto[]>([]);
  protected readonly requests = signal<readonly ChangeRequestDto[]>([]);
  private readonly groupNames = signal<ReadonlyMap<number, string>>(new Map());
  protected readonly isLoading = signal(true);
  protected readonly errorMessage = signal<string | null>(null);
  protected readonly cancellingId = signal<number | null>(null);
  protected readonly isEmpty = computed(() => !this.isLoading() && this.requests().length === 0);

  protected readonly paths = APP_PATHS;
  protected readonly statusLabel = requestStatusLabel;
  protected readonly statusClass = requestStatusClass;
  private readonly selectedId = signal<number | null>(null);
  protected readonly updateNotice = signal<string | null>(null);
  // The first (newest) request is shown until the student picks another one.
  protected readonly selectedRequest = computed<ChangeRequestDto | null>(() => {
    const requests = this.requests();
    return requests.find((request) => request.id === this.selectedId()) ?? requests[0] ?? null;
  });

  ngOnInit(): void {
    this.load();
    this.realtime.requestsChanged$.pipe(takeUntilDestroyed(this.destroyRef)).subscribe(() => {
      this.updateNotice.set('Your requests have just been updated.');
      this.load();
    });
  }

  protected select(request: ChangeRequestDto): void {
    this.selectedId.set(request.id);
  }

  private load(): void {
    forkJoin({
      assignments: this.studentApi.getAssignments(),
      requests: this.studentApi.getRequests(),
    }).subscribe({
      next: ({ assignments, requests }) => {
        this.assignments.set(assignments);
        this.requests.set(requests);
        this.isLoading.set(false);
        this.loadGroupNames(assignments);
      },
      error: () => {
        this.errorMessage.set(LOAD_ERROR);
        this.isLoading.set(false);
      },
    });
  }

  protected cancelRequest(request: ChangeRequestDto): void {
    if (this.cancellingId() !== null) {
      return;
    }

    this.cancellingId.set(request.id);
    this.errorMessage.set(null);

    this.studentApi.cancelRequest(request.id).subscribe({
      next: () => {
        this.cancellingId.set(null);
        this.requests.update((current) =>
          current.map((existing) => (existing.id === request.id ? { ...existing, status: 'Cancelled' } : existing)),
        );
      },
      error: () => {
        this.cancellingId.set(null);
        this.errorMessage.set(CANCEL_ERROR);
      },
    });
  }

  protected groupNameOf(groupId: number): string {
    return this.groupNames().get(groupId) ?? `#${groupId}`;
  }

  protected blockNameOf(studyBlockId: number): string {
    return this.assignments().find((assignment) => assignment.studyBlockId === studyBlockId)?.studyBlockName ?? `#${studyBlockId}`;
  }

  // A request only mentions group ids: the names come from the groups of the student's own blocks.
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
}
