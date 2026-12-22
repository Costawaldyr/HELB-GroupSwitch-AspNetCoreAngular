import { HttpErrorResponse } from '@angular/common/http';
import { Component, OnInit, computed, inject, signal } from '@angular/core';
import { ActivatedRoute, Router, RouterLink } from '@angular/router';
import { APP_PATHS } from '../../../core/app-paths';
import { MyAssignmentDto, MyGroupOptionDto, StudentApiService } from '../../../core/student/student-api.service';

const LOAD_ERROR = 'Unable to load your assignments.';
const GROUPS_ERROR = 'Unable to load the groups of this study block.';
const SEND_ERROR = 'The request could not be sent.';
const MAX_REASON_LENGTH = 1000;

@Component({
  selector: 'app-new-request',
  imports: [RouterLink],
  templateUrl: './new-request.html',
  styleUrl: './new-request.css',
})
export class NewRequest implements OnInit {
  private readonly studentApi = inject(StudentApiService);
  private readonly router = inject(Router);
  private readonly route = inject(ActivatedRoute);

  protected readonly paths = APP_PATHS;

  protected readonly maxReasonLength = MAX_REASON_LENGTH;
  protected readonly assignments = signal<readonly MyAssignmentDto[]>([]);
  protected readonly groups = signal<readonly MyGroupOptionDto[]>([]);
  protected readonly selectedBlockId = signal<number | null>(null);
  protected readonly targetGroupId = signal<number | null>(null);
  protected readonly reason = signal('');
  protected readonly isSending = signal(false);
  protected readonly errorMessage = signal<string | null>(null);

  protected readonly currentAssignment = computed(
    () => this.assignments().find((assignment) => assignment.studyBlockId === this.selectedBlockId()) ?? null,
  );
  // The student can only ask for another group of the same block.
  protected readonly targetOptions = computed(() => {
    const current = this.currentAssignment();
    return this.groups().filter((group) => group.id !== current?.groupId);
  });
  protected readonly canSend = computed(
    () => this.targetGroupId() !== null && this.reason().trim().length > 0 && !this.isSending(),
  );

  ngOnInit(): void {
    this.studentApi.getAssignments().subscribe({
      next: (assignments) => {
        this.assignments.set(assignments);
        if (assignments.length > 0) {
          const requestedBlockId = Number(this.route.snapshot.queryParamMap.get('block'));
          const requested = assignments.find((assignment) => assignment.studyBlockId === requestedBlockId);
          this.selectBlock((requested ?? assignments[0]).studyBlockId);
        }
      },
      error: () => this.errorMessage.set(LOAD_ERROR),
    });
  }

  protected onBlockChange(event: Event): void {
    this.selectBlock(Number((event.target as HTMLSelectElement).value));
  }

  protected selectTarget(groupId: number): void {
    this.targetGroupId.set(groupId);
  }

  protected onReasonInput(event: Event): void {
    this.reason.set((event.target as HTMLTextAreaElement).value);
  }

  protected send(): void {
    const studyBlockId = this.selectedBlockId();
    const targetGroupId = this.targetGroupId();
    if (!this.canSend() || studyBlockId === null || targetGroupId === null) {
      return;
    }

    this.isSending.set(true);
    this.errorMessage.set(null);

    this.studentApi.createRequest({ studyBlockId, targetGroupId, reason: this.reason().trim() }).subscribe({
      next: () => void this.router.navigateByUrl('/my-requests'),
      error: (error: HttpErrorResponse) => {
        this.isSending.set(false);
        this.errorMessage.set(this.describe(error));
      },
    });
  }

  private selectBlock(studyBlockId: number): void {
    this.selectedBlockId.set(studyBlockId);
    this.targetGroupId.set(null);
    this.groups.set([]);

    this.studentApi.getGroupsOfBlock(studyBlockId).subscribe({
      next: (groups) => this.groups.set(groups),
      error: () => this.errorMessage.set(GROUPS_ERROR),
    });
  }

  // The API explains a refusal in the title of its ProblemDetails (pending request, group not in block…).
  private describe(error: HttpErrorResponse): string {
    const title = typeof error.error?.title === 'string' ? error.error.title : null;
    return title ?? SEND_ERROR;
  }
}
