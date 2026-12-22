import { DatePipe } from '@angular/common';
import { Component, DestroyRef, OnInit, computed, inject, signal } from '@angular/core';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { RealtimeService } from '../../../core/realtime/realtime.service';
import { ActivatedRoute, Router, RouterLink } from '@angular/router';
import {
  AlertTriangleIcon,
  ArrowLeftIcon,
  CalendarDaysIcon,
  CheckIcon,
  LucideAngularModule,
  PencilIcon,
  SlidersHorizontalIcon,
  Trash2Icon,
  UserRoundIcon,
} from 'lucide-angular';
import { forkJoin } from 'rxjs';
import { APP_PATHS } from '../../../core/app-paths';
import { ConfirmDialog } from '../../../shared/confirm-dialog/confirm-dialog';
import { ChangeRequestDto, ChangeRequestsService } from '../../../core/requests/change-requests.service';
import { AssignmentsService } from '../../assignments/assignments.service';
import { CategoriesService, VirtualCategoryDto } from '../../categories/categories.service';
import { AccountForm } from '../account-form/account-form';
import { HttpErrorResponse } from '@angular/common/http';
import {
  AssignmentResponse,
  StudentGroupOption,
  StudentResponse,
  StudyBlockOption,
} from '../students.models';
import { StudentsService } from '../students.service';

const INVALID_STUDENT_ID_MESSAGE = 'Invalid student identifier.';
const LOAD_ERROR_MESSAGE = 'Unable to load the student record.';
const GROUPS_ERROR_MESSAGE = 'Unable to load the groups of this block.';
const ASSIGNMENT_ERROR_MESSAGE = 'Unable to change this assignment.';
const REMOVE_ERROR_MESSAGE = 'Unable to remove this assignment.';
const BLOCKS_ERROR_MESSAGE = 'Unable to load the study blocks.';
const CATEGORIES_ERROR_MESSAGE = 'Unable to save the categories.';
const DELETE_ERROR_MESSAGE = 'Unable to delete this student.';
const FIRST_CHARACTER_INDEX = 0;

@Component({
  selector: 'app-student-detail',
  imports: [AccountForm, ConfirmDialog, DatePipe, LucideAngularModule, RouterLink],
  templateUrl: './student-detail.html',
  styleUrl: './student-detail.css',
})
export class StudentDetail implements OnInit {
  private currentStudentId = 0;
  private readonly route = inject(ActivatedRoute);
  private readonly realtime = inject(RealtimeService);
  private readonly destroyRef = inject(DestroyRef);
  private readonly router = inject(Router);
  private readonly studentsService = inject(StudentsService);
  private readonly assignmentsService = inject(AssignmentsService);
  private readonly changeRequestsService = inject(ChangeRequestsService);
  private readonly categoriesService = inject(CategoriesService);

  protected readonly icons = {
    back: ArrowLeftIcon,
    student: UserRoundIcon,
    edit: PencilIcon,
    assignment: SlidersHorizontalIcon,
    delete: Trash2Icon,
    schedule: CalendarDaysIcon,
    warning: AlertTriangleIcon,
    check: CheckIcon,
  };
  protected readonly studentsPath = APP_PATHS.students;
  protected readonly schedulesPath = APP_PATHS.schedules;

  protected readonly student = signal<StudentResponse | null>(null);
  protected readonly isLoading = signal(true);
  protected readonly errorMessage = signal<string | null>(null);
  protected readonly deletionErrorMessage = signal<string | null>(null);
  protected readonly groupDetails = signal<Record<number, StudentGroupOption>>({});

  protected readonly isAccountFormOpen = signal(false);
  protected readonly isDeleteDialogOpen = signal(false);
  protected readonly isDeleting = signal(false);

  protected readonly editingAssignmentBlockId = signal<number | null>(null);
  protected readonly assignmentGroups = signal<StudentGroupOption[]>([]);
  protected readonly selectedGroupId = signal<number | null>(null);
  protected readonly isLoadingGroups = signal(false);
  protected readonly isSavingAssignment = signal(false);
  protected readonly assignmentErrorMessage = signal<string | null>(null);

  protected readonly allCategories = signal<readonly VirtualCategoryDto[]>([]);
  protected readonly isEditingCategories = signal(false);
  protected readonly selectedCategoryIds = signal<ReadonlySet<number>>(new Set());
  protected readonly requestHistory = signal<readonly ChangeRequestDto[]>([]);
  protected readonly assignmentToRemove = signal<AssignmentResponse | null>(null);
  protected readonly isRemoving = signal(false);
  protected readonly allBlocks = signal<readonly StudyBlockOption[]>([]);
  protected readonly isAddingAssignment = signal(false);
  protected readonly newBlockId = signal<number | null>(null);
  protected readonly newBlockGroups = signal<StudentGroupOption[]>([]);
  protected readonly newGroupId = signal<number | null>(null);
  protected readonly freeBlocks = computed(() => {
    const usedBlockIds = new Set(this.student()?.assignments.map((assignment) => assignment.studyBlockId) ?? []);
    return this.allBlocks().filter((block) => !usedBlockIds.has(block.id));
  });

  protected readonly fullName = computed(() => {
    const currentStudent = this.student();
    return currentStudent === null ? '' : `${currentStudent.firstName} ${currentStudent.lastName}`;
  });

  protected readonly initials = computed(() => {
    const currentStudent = this.student();
    if (currentStudent === null) {
      return '';
    }

    return `${currentStudent.firstName.charAt(FIRST_CHARACTER_INDEX)}${currentStudent.lastName.charAt(FIRST_CHARACTER_INDEX)}`.toUpperCase();
  });

  protected readonly assignmentCountLabel = computed(() => {
    const count = this.student()?.assignments.length ?? 0;
    return count === 0 ? 'No assignments' : `${count} assignment${count > 1 ? 's' : ''}`;
  });

  protected readonly blockSummary = computed(() => {
    const blocks = [
      ...new Set(this.student()?.assignments.map((assignment) => assignment.studyBlockName) ?? []),
    ];
    return blocks.length === 0 ? 'No blocks' : `Blocks: ${blocks.join(', ')}`;
  });

  ngOnInit(): void {
    // The route component is reused when the global search opens another student: follow the id parameter.
    this.route.paramMap.pipe(takeUntilDestroyed(this.destroyRef)).subscribe((params) => {
      const studentId = Number(params.get('id'));
      this.currentStudentId = studentId;
      if (!Number.isInteger(studentId) || studentId <= 0) {
        this.errorMessage.set(INVALID_STUDENT_ID_MESSAGE);
        this.isLoading.set(false);
        return;
      }

      this.loadStudent(studentId);
    });
    this.realtime.refreshOnChange(this.destroyRef, () => {
      if (this.currentStudentId > 0) {
        this.loadStudent(this.currentStudentId);
      }
    });
  }

  protected goBack(): void {
    this.router.navigate([this.studentsPath]);
  }

  protected openAccountForm(): void {
    this.isAccountFormOpen.set(true);
  }

  protected closeAccountForm(): void {
    this.isAccountFormOpen.set(false);
  }

  protected onAccountSaved(): void {
    this.isAccountFormOpen.set(false);
    this.reloadStudent();
  }

  protected askToDelete(): void {
    this.deletionErrorMessage.set(null);
    this.isDeleteDialogOpen.set(true);
  }

  protected cancelDelete(): void {
    this.isDeleteDialogOpen.set(false);
  }

  protected confirmDelete(): void {
    const currentStudent = this.student();
    if (currentStudent === null || this.isDeleting()) {
      return;
    }

    this.isDeleting.set(true);
    this.studentsService.delete(currentStudent.id).subscribe({
      next: () => this.router.navigate([this.studentsPath]),
      error: () => {
        this.deletionErrorMessage.set(DELETE_ERROR_MESSAGE);
        this.isDeleting.set(false);
        this.isDeleteDialogOpen.set(false);
      },
    });
  }

  protected startAssignmentEdit(assignment: AssignmentResponse): void {
    this.editingAssignmentBlockId.set(assignment.studyBlockId);
    this.selectedGroupId.set(assignment.studentGroupId);
    this.assignmentErrorMessage.set(null);
    this.isLoadingGroups.set(true);

    this.studentsService.getGroupsByStudyBlock(assignment.studyBlockId).subscribe({
      next: (groups) => {
        this.assignmentGroups.set(groups);
        this.isLoadingGroups.set(false);
      },
      error: () => {
        this.assignmentGroups.set([]);
        this.assignmentErrorMessage.set(GROUPS_ERROR_MESSAGE);
        this.isLoadingGroups.set(false);
      },
    });
  }

  protected cancelAssignmentEdit(): void {
    this.editingAssignmentBlockId.set(null);
    this.assignmentGroups.set([]);
    this.selectedGroupId.set(null);
    this.assignmentErrorMessage.set(null);
  }

  protected onGroupSelected(value: string): void {
    const groupId = Number(value);
    this.selectedGroupId.set(Number.isInteger(groupId) && groupId > 0 ? groupId : null);
  }

  protected saveAssignment(assignment: AssignmentResponse): void {
    const currentStudent = this.student();
    const groupId = this.selectedGroupId();
    if (currentStudent === null || groupId === null || this.isSavingAssignment()) {
      return;
    }

    this.isSavingAssignment.set(true);
    this.assignmentErrorMessage.set(null);
    this.assignmentsService
      .update(currentStudent.id, assignment.studyBlockId, { studentGroupId: groupId })
      .subscribe({
        next: () => {
          this.cancelAssignmentEdit();
          this.isSavingAssignment.set(false);
          this.reloadStudent();
        },
        error: () => {
          this.assignmentErrorMessage.set(ASSIGNMENT_ERROR_MESSAGE);
          this.isSavingAssignment.set(false);
        },
      });
  }

  protected groupCapacityLabel(assignment: AssignmentResponse): string | null {
    const group = this.groupDetails()[assignment.studentGroupId];
    if (group?.capacity == null || group.assignedCount === undefined) {
      return null;
    }

    return `${group.assignedCount} / ${group.capacity}`;
  }

  protected assignmentCount(assignment: AssignmentResponse): number | null {
    return this.groupDetails()[assignment.studentGroupId]?.assignedCount ?? null;
  }

  protected capacityPercent(assignment: AssignmentResponse): number | null {
    const group = this.groupDetails()[assignment.studentGroupId];
    if (group?.capacity == null || group.assignedCount === undefined) {
      return null;
    }

    return Math.min(100, (group.assignedCount / group.capacity) * 100);
  }

  protected startCategoryEdit(): void {
    const currentStudent = this.student();
    if (currentStudent === null) {
      return;
    }

    this.selectedCategoryIds.set(new Set(currentStudent.virtualCategories.map((category) => category.id)));
    this.isEditingCategories.set(true);
    this.categoriesService.getAll().subscribe({
      next: (categories) => this.allCategories.set(categories),
      error: () => this.assignmentErrorMessage.set(CATEGORIES_ERROR_MESSAGE),
    });
  }

  protected cancelCategoryEdit(): void {
    this.isEditingCategories.set(false);
  }

  protected toggleCategory(categoryId: number): void {
    const next = new Set(this.selectedCategoryIds());
    if (!next.delete(categoryId)) {
      next.add(categoryId);
    }
    this.selectedCategoryIds.set(next);
  }

  protected saveCategories(): void {
    const currentStudent = this.student();
    if (currentStudent === null) {
      return;
    }

    this.categoriesService.setStudentCategories(currentStudent.id, [...this.selectedCategoryIds()]).subscribe({
      next: () => {
        this.isEditingCategories.set(false);
        this.reloadStudent();
      },
      error: (error: HttpErrorResponse) =>
        this.assignmentErrorMessage.set(this.serverTitleOf(error) ?? CATEGORIES_ERROR_MESSAGE),
    });
  }

  protected askToRemove(assignment: AssignmentResponse): void {
    this.assignmentErrorMessage.set(null);
    this.assignmentToRemove.set(assignment);
  }

  protected cancelRemove(): void {
    this.assignmentToRemove.set(null);
  }

  protected confirmRemove(): void {
    const currentStudent = this.student();
    const assignment = this.assignmentToRemove();
    if (currentStudent === null || assignment === null || this.isRemoving()) {
      return;
    }

    this.isRemoving.set(true);
    this.assignmentsService.remove(currentStudent.id, assignment.studyBlockId).subscribe({
      next: () => {
        this.isRemoving.set(false);
        this.assignmentToRemove.set(null);
        this.reloadStudent();
      },
      error: (error: HttpErrorResponse) => {
        this.isRemoving.set(false);
        this.assignmentToRemove.set(null);
        this.assignmentErrorMessage.set(this.serverTitleOf(error) ?? REMOVE_ERROR_MESSAGE);
      },
    });
  }

  protected startAddAssignment(): void {
    this.assignmentErrorMessage.set(null);
    this.isAddingAssignment.set(true);
    this.newBlockId.set(null);
    this.newGroupId.set(null);
    this.newBlockGroups.set([]);

    this.studentsService.getStudyBlocks().subscribe({
      next: (blocks) => this.allBlocks.set(blocks),
      error: () => this.assignmentErrorMessage.set(BLOCKS_ERROR_MESSAGE),
    });
  }

  protected cancelAddAssignment(): void {
    this.isAddingAssignment.set(false);
  }

  protected onNewBlockSelected(value: string): void {
    const blockId = Number(value);
    this.newBlockId.set(Number.isInteger(blockId) && blockId > 0 ? blockId : null);
    this.newGroupId.set(null);
    this.newBlockGroups.set([]);

    if (this.newBlockId() === null) {
      return;
    }

    this.studentsService.getGroupsByStudyBlock(blockId).subscribe({
      next: (groups) => this.newBlockGroups.set(groups),
      error: () => this.assignmentErrorMessage.set(GROUPS_ERROR_MESSAGE),
    });
  }

  protected onNewGroupSelected(value: string): void {
    const groupId = Number(value);
    this.newGroupId.set(Number.isInteger(groupId) && groupId > 0 ? groupId : null);
  }

  protected saveNewAssignment(): void {
    const currentStudent = this.student();
    const blockId = this.newBlockId();
    const groupId = this.newGroupId();
    if (currentStudent === null || blockId === null || groupId === null || this.isSavingAssignment()) {
      return;
    }

    this.isSavingAssignment.set(true);
    this.assignmentsService.update(currentStudent.id, blockId, { studentGroupId: groupId }).subscribe({
      next: () => {
        this.isSavingAssignment.set(false);
        this.isAddingAssignment.set(false);
        this.reloadStudent();
      },
      error: (error: HttpErrorResponse) => {
        this.isSavingAssignment.set(false);
        this.assignmentErrorMessage.set(this.serverTitleOf(error) ?? ASSIGNMENT_ERROR_MESSAGE);
      },
    });
  }

  protected groupNameOf(groupId: number): string {
    return this.groupDetails()[groupId]?.name ?? `#${groupId}`;
  }

  protected blockNameOf(studyBlockId: number): string {
    return (
      this.student()?.assignments.find((assignment) => assignment.studyBlockId === studyBlockId)?.studyBlockName ??
      `#${studyBlockId}`
    );
  }

  // The API explains a refusal in the title of its ProblemDetails (group full, group not in block…).
  private serverTitleOf(error: HttpErrorResponse): string | null {
    return typeof error.error?.title === 'string' ? error.error.title : null;
  }

  private reloadStudent(): void {
    const currentStudent = this.student();
    if (currentStudent !== null) {
      this.loadStudent(currentStudent.id);
    }
  }

  private loadStudent(studentId: number): void {
    this.isLoading.set(true);
    this.errorMessage.set(null);

    this.studentsService.getById(studentId).subscribe({
      next: (student) => {
        this.student.set(student);
        this.isLoading.set(false);
        this.loadGroupDetails(student);
        this.loadRequestHistory(student.id);
      },
      error: () => {
        this.student.set(null);
        this.errorMessage.set(LOAD_ERROR_MESSAGE);
        this.isLoading.set(false);
      },
    });
  }

  private loadRequestHistory(studentId: number): void {
    this.changeRequestsService.getByStudent(studentId).subscribe({
      next: (requests) => this.requestHistory.set(requests),
      error: () => this.requestHistory.set([]),
    });
  }

  private loadGroupDetails(student: StudentResponse): void {
    const studyBlockIds = [
      ...new Set(student.assignments.map((assignment) => assignment.studyBlockId)),
    ];
    if (studyBlockIds.length === 0) {
      this.groupDetails.set({});
      return;
    }

    forkJoin(
      studyBlockIds.map((studyBlockId) => this.studentsService.getGroupsByStudyBlock(studyBlockId)),
    ).subscribe({
      next: (groupsByBlock) => {
        const groups = groupsByBlock.flat();
        this.groupDetails.set(Object.fromEntries(groups.map((group) => [group.id, group])));
      },
      error: () => this.groupDetails.set({}),
    });
  }
}
