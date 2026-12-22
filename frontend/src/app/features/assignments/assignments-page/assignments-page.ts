import { HttpErrorResponse } from '@angular/common/http';
import { DestroyRef, Component, OnInit, computed, inject, signal } from '@angular/core';
import { RealtimeService } from '../../../core/realtime/realtime.service';
import { FormsModule } from '@angular/forms';
import { ActivatedRoute } from '@angular/router';
import { finalize } from 'rxjs';
import { StudentGroup } from '../../groups/groups.models';
import { GroupsService } from '../../groups/groups.service';
import {
  AssignmentResponse,
  StudentResponse,
  StudyBlockOption,
} from '../../students/students.models';
import { StudentsService } from '../../students/students.service';
import { DistributionPlan } from '../assignments.models';
import { AssignmentsService } from '../assignments.service';

const FIRST_PAGE = 1;
const PAGE_SIZE = 50;
const SEARCH_QUERY_PARAM = 'search';
const LOAD_ERROR = 'Unable to load distribution data.';
const DISTRIBUTION_ERROR = 'Unable to compute or apply the distribution.';
const SAVE_ERROR = 'Unable to save this assignment. The group may be full.';

@Component({
  selector: 'app-assignments-page',
  imports: [FormsModule],
  templateUrl: './assignments-page.html',
  styleUrl: './assignments-page.css',
})
export class AssignmentsPage implements OnInit {
  private readonly realtime = inject(RealtimeService);
  private readonly destroyRef = inject(DestroyRef);
  private readonly route = inject(ActivatedRoute);
  private readonly studentsService = inject(StudentsService);
  private readonly assignmentsService = inject(AssignmentsService);
  private readonly groupsService = inject(GroupsService);

  protected readonly students = signal<StudentResponse[]>([]);
  protected readonly blocks = signal<StudyBlockOption[]>([]);
  protected readonly groups = signal<StudentGroup[]>([]);
  protected readonly selectedBlockId = signal<number | null>(null);
  protected readonly selectedStudentId = signal<number | null>(null);
  protected readonly selectedGroupId = signal<number | null>(null);
  protected readonly searchTerm = signal('');
  protected readonly page = signal(FIRST_PAGE);
  protected readonly totalCount = signal(0);
  protected readonly savingStudentId = signal<number | null>(null);
  protected readonly isLoading = signal(true);
  protected readonly errorMessage = signal<string | null>(null);
  protected readonly successMessage = signal<string | null>(null);
  protected readonly plan = signal<DistributionPlan | null>(null);
  protected readonly isDistributing = signal(false);

  protected readonly selectedBlock = computed(
    () => this.blocks().find((block) => block.id === this.selectedBlockId()) ?? null,
  );
  protected readonly selectedStudent = computed(
    () => this.students().find((student) => student.id === this.selectedStudentId()) ?? null,
  );
  protected readonly currentAssignment = computed(() => {
    const student = this.selectedStudent();
    const blockId = this.selectedBlockId();
    return student === null || blockId === null
      ? null
      : (student.assignments.find((assignment) => assignment.studyBlockId === blockId) ?? null);
  });
  protected readonly totalPages = computed(() =>
    Math.max(FIRST_PAGE, Math.ceil(this.totalCount() / PAGE_SIZE)),
  );
  protected readonly firstItem = computed(() =>
    this.totalCount() === 0 ? 0 : (this.page() - 1) * PAGE_SIZE + 1,
  );
  protected readonly lastItem = computed(() =>
    Math.min(this.page() * PAGE_SIZE, this.totalCount()),
  );
  protected readonly totalCapacity = computed(() =>
    this.groups().reduce((total, group) => total + (group.capacity ?? 0), 0),
  );
  protected readonly assignedStudents = computed(() =>
    this.groups().reduce((total, group) => total + group.assignedCount, 0),
  );
  protected readonly unassignedCount = computed(
    () =>
      this.students().filter(
        (student) =>
          !student.assignments.some(
            (assignment) => assignment.studyBlockId === this.selectedBlockId(),
          ),
      ).length,
  );

  ngOnInit(): void {
    this.realtime.refreshOnChange(this.destroyRef, () => { this.loadGroups(); });
    this.route.queryParamMap.subscribe((params) => {
      const searchTerm = params.get(SEARCH_QUERY_PARAM)?.trim() ?? '';
      this.searchTerm.set(searchTerm);
      this.page.set(FIRST_PAGE);
      this.loadStudents(searchTerm);
    });
    this.loadBlocks();
  }

  protected onBlockChange(value: string): void {
    const blockId = Number(value);
    this.selectedBlockId.set(Number.isInteger(blockId) && blockId > 0 ? blockId : null);
    this.selectedStudentId.set(null);
    this.selectedGroupId.set(null);
    this.page.set(FIRST_PAGE);
    this.loadGroups();
  }

  protected onStudentChange(value: string): void {
    const studentId = Number(value);
    this.selectedStudentId.set(Number.isInteger(studentId) && studentId > 0 ? studentId : null);
    this.selectedGroupId.set(this.currentAssignment()?.studentGroupId ?? null);
    this.successMessage.set(null);
  }

  protected onGroupChange(value: string): void {
    const groupId = Number(value);
    this.selectedGroupId.set(Number.isInteger(groupId) && groupId > 0 ? groupId : null);
    this.successMessage.set(null);
  }

  protected groupLabel(assignment: AssignmentResponse): string {
    return assignment.studentGroupName;
  }

  protected capacityPercent(group: StudentGroup): number {
    return group.capacity === null || group.capacity <= 0
      ? 0
      : Math.min(100, (group.assignedCount / group.capacity) * 100);
  }

  protected groupAvailability(group: StudentGroup): string {
    if (group.capacity === null) return 'Capacity not set';
    const places = Math.max(0, group.capacity - group.assignedCount);
    return places === 0 ? 'Full' : `${places} places`;
  }

  protected isGroupFull(group: StudentGroup): boolean {
    return (
      group.capacity !== null &&
      group.assignedCount >= group.capacity &&
      group.id !== this.currentAssignment()?.studentGroupId
    );
  }

  protected canSave(): boolean {
    const currentGroupId = this.currentAssignment()?.studentGroupId ?? null;
    return (
      this.selectedStudent() !== null &&
      this.selectedGroupId() !== null &&
      this.selectedGroupId() !== currentGroupId &&
      this.savingStudentId() === null
    );
  }

  protected saveAssignment(): void {
    const student = this.selectedStudent();
    const blockId = this.selectedBlockId();
    const groupId = this.selectedGroupId();
    if (student === null || blockId === null || groupId === null || !this.canSave()) return;

    this.savingStudentId.set(student.id);
    this.errorMessage.set(null);
    this.successMessage.set(null);
    this.assignmentsService
      .update(student.id, blockId, { studentGroupId: groupId })
      .pipe(finalize(() => this.savingStudentId.set(null)))
      .subscribe({
        next: () => {
          this.successMessage.set('Assignment saved. Other blocks are unchanged.');
          this.loadGroups();
          this.loadStudents();
        },
        error: () => this.errorMessage.set(SAVE_ERROR),
      });
  }

  protected previewDistribution(newSeed = false): void {
    const blockId = this.selectedBlockId();
    if (blockId === null || this.isDistributing()) return;

    const seed = newSeed ? undefined : (this.plan()?.seed ?? undefined);
    this.isDistributing.set(true);
    this.errorMessage.set(null);
    this.successMessage.set(null);
    this.assignmentsService
      .previewDistribution(blockId, seed)
      .pipe(finalize(() => this.isDistributing.set(false)))
      .subscribe({
        next: (plan) => this.plan.set(plan),
        error: (error: HttpErrorResponse) =>
          this.errorMessage.set(error.error?.title ?? DISTRIBUTION_ERROR),
      });
  }

  protected applyDistribution(): void {
    const plan = this.plan();
    if (plan === null || plan.placements.length === 0 || this.isDistributing()) return;

    this.isDistributing.set(true);
    this.errorMessage.set(null);
    this.assignmentsService
      .applyDistribution(plan.studyBlockId, plan.seed)
      .pipe(finalize(() => this.isDistributing.set(false)))
      .subscribe({
        next: (applied) => {
          this.plan.set(null);
          this.successMessage.set(
            `${applied.placements.length} students placed. ${applied.unplaced.length} left unplaced.`,
          );
          this.loadGroups();
        },
        error: (error: HttpErrorResponse) =>
          this.errorMessage.set(error.error?.title ?? DISTRIBUTION_ERROR),
      });
  }

  protected discardPlan(): void {
    this.plan.set(null);
  }

  protected goToPage(page: number): void {
    if (page < FIRST_PAGE || page > this.totalPages()) return;
    this.page.set(page);
    this.loadStudents();
  }

  private loadBlocks(): void {
    this.groupsService.getBlocks().subscribe({
      next: (blocks) => {
        this.blocks.set(blocks);
        this.selectedBlockId.set(blocks[0]?.id ?? null);
        this.loadGroups();
      },
      error: () => {
        this.errorMessage.set(LOAD_ERROR);
        this.isLoading.set(false);
      },
    });
  }

  private loadGroups(): void {
    const blockId = this.selectedBlockId();
    if (blockId === null) {
      this.groups.set([]);
      this.students.set([]);
      this.totalCount.set(0);
      this.isLoading.set(false);
      return;
    }

    this.groupsService.getGroups(blockId).subscribe({
      next: (groups) => {
        this.groups.set(groups);
        this.loadStudents();
      },
      error: () => {
        this.groups.set([]);
        this.errorMessage.set(LOAD_ERROR);
        this.isLoading.set(false);
      },
    });
  }

  private loadStudents(search = this.searchTerm()): void {
    const blockId = this.selectedBlockId();
    if (blockId === null) return;
    this.isLoading.set(true);
    this.errorMessage.set(null);
    this.studentsService
      .getPage({
        search: search || undefined,
        studyBlockIds: [blockId],
        page: this.page(),
        pageSize: PAGE_SIZE,
      })
      .subscribe({
        next: (result) => {
          this.students.set(result.items);
          this.totalCount.set(result.totalCount);
          if (
            !result.items.some((student) => student.id === this.selectedStudentId()) &&
            result.items.length > 0
          ) {
            this.selectedStudentId.set(result.items[0].id);
            this.selectedGroupId.set(
              result.items[0].assignments.find((assignment) => assignment.studyBlockId === blockId)
                ?.studentGroupId ?? null,
            );
          } else {
            this.selectedGroupId.set(this.currentAssignment()?.studentGroupId ?? null);
          }
          this.isLoading.set(false);
        },
        error: () => {
          this.errorMessage.set(LOAD_ERROR);
          this.isLoading.set(false);
        },
      });
  }
}
