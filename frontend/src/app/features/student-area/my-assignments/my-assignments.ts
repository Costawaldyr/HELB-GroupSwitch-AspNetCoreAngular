import { Component, DestroyRef, OnInit, computed, inject, signal } from '@angular/core';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { RouterLink } from '@angular/router';
import { APP_PATHS } from '../../../core/app-paths';
import { RealtimeService } from '../../../core/realtime/realtime.service';
import { MyAssignmentDto, MyGroupOptionDto, StudentApiService } from '../../../core/student/student-api.service';

const LOAD_ERROR = 'Unable to load your assignments.';
const GROUPS_ERROR = 'Unable to load the groups of this study block.';

@Component({
  selector: 'app-my-assignments',
  imports: [RouterLink],
  templateUrl: './my-assignments.html',
  styleUrl: './my-assignments.css',
})
export class MyAssignments implements OnInit {
  private readonly studentApi = inject(StudentApiService);
  private readonly realtime = inject(RealtimeService);
  private readonly destroyRef = inject(DestroyRef);

  protected readonly paths = APP_PATHS;
  protected readonly assignments = signal<readonly MyAssignmentDto[]>([]);
  protected readonly isLoading = signal(true);
  protected readonly errorMessage = signal<string | null>(null);
  protected readonly isEmpty = computed(() => !this.isLoading() && this.assignments().length === 0);

  protected readonly selectedBlockId = signal<number | null>(null);
  protected readonly blockGroups = signal<readonly MyGroupOptionDto[]>([]);
  protected readonly groupsLoading = signal(false);
  protected readonly selectedAssignment = computed(
    () => this.assignments().find((assignment) => assignment.studyBlockId === this.selectedBlockId()) ?? null,
  );

  ngOnInit(): void {
    this.load();
    this.realtime.refreshOnChange(this.destroyRef, () => this.load());
  }

  protected onBlockChange(event: Event): void {
    this.selectBlock(Number((event.target as HTMLSelectElement).value));
  }

  private load(): void {
    this.studentApi.getAssignments().subscribe({
      next: (assignments) => {
        this.assignments.set(assignments);
        this.isLoading.set(false);
        const selected = this.selectedBlockId();
        const stillExists = assignments.some((assignment) => assignment.studyBlockId === selected);
        if (!stillExists && assignments.length > 0) {
          this.selectBlock(assignments[0].studyBlockId);
        }
      },
      error: () => {
        this.errorMessage.set(LOAD_ERROR);
        this.isLoading.set(false);
      },
    });
  }

  private selectBlock(studyBlockId: number): void {
    this.selectedBlockId.set(studyBlockId);
    this.blockGroups.set([]);
    this.groupsLoading.set(true);

    this.studentApi.getGroupsOfBlock(studyBlockId).subscribe({
      next: (groups) => {
        this.blockGroups.set(groups);
        this.groupsLoading.set(false);
      },
      error: () => {
        this.errorMessage.set(GROUPS_ERROR);
        this.groupsLoading.set(false);
      },
    });
  }
}
