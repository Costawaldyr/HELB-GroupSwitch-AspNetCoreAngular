import { DestroyRef, Component, OnInit, computed, inject, signal } from '@angular/core';
import { RealtimeService } from '../../../core/realtime/realtime.service';
import { ActivatedRoute, Router, RouterLink } from '@angular/router';
import { finalize, forkJoin } from 'rxjs';
import { APP_PATHS } from '../../../core/app-paths';
import { ConfirmDialog } from '../../../shared/confirm-dialog/confirm-dialog';
import { AccountForm } from '../account-form/account-form';
import {
  StudentGroupOption,
  StudentListQuery,
  StudentResponse,
  StudyBlockOption,
} from '../students.models';
import { StudentsService } from '../students.service';

type AssignmentFilter = 'all' | 'assigned' | 'unassigned';

const FIRST_PAGE = 1;
const DEFAULT_PAGE_SIZE = 8;
const NO_ITEMS = 0;
const FIRST_CHARACTER_INDEX = 0;
const SEARCH_QUERY_PARAM = 'search';
const TOAST_DURATION_MS = 6000;
const LOAD_ERROR_MESSAGE = 'Unable to load the student list.';
const DELETE_ERROR_MESSAGE = 'Unable to delete this student.';
const BULK_DELETE_ERROR_MESSAGE = 'Unable to delete all selected students.';

@Component({
  selector: 'app-students-list',
  imports: [AccountForm, ConfirmDialog, RouterLink],
  templateUrl: './students-list.html',
  styleUrl: './students-list.css',
})
export class StudentsList implements OnInit {
  private readonly realtime = inject(RealtimeService);
  private readonly destroyRef = inject(DestroyRef);
  private readonly studentsService = inject(StudentsService);
  private readonly route = inject(ActivatedRoute);
  private readonly router = inject(Router);

  protected readonly studentsPath = APP_PATHS.students;
  protected readonly importsPath = APP_PATHS.imports;

  readonly students = signal<StudentResponse[]>([]);
  readonly totalCount = signal(NO_ITEMS);
  readonly isLoading = signal(false);
  readonly errorMessage = signal<string | null>(null);
  readonly toast = signal<{ kind: 'success' | 'warning'; message: string } | null>(null);
  readonly isFormOpen = signal(false);
  readonly editingStudent = signal<StudentResponse | null>(null);

  readonly assignmentFilter = signal<AssignmentFilter>('all');
  readonly filterBlockId = signal<number | null>(null);
  readonly searchTerm = signal('');
  readonly page = signal(FIRST_PAGE);
  readonly pageSize = signal(DEFAULT_PAGE_SIZE);

  readonly pendingDeletion = signal<StudentResponse | null>(null);
  readonly isDeleting = signal(false);

  readonly selectedIds = signal<ReadonlySet<number>>(new Set());
  readonly isBulkDeletePending = signal(false);
  readonly isBulkDeleting = signal(false);

  readonly studyBlocks = signal<StudyBlockOption[]>([]);
  readonly studentGroups = signal<StudentGroupOption[]>([]);

  readonly deletionMessage = computed(() => {
    const student = this.pendingDeletion();

    if (student === null) {
      return '';
    }

    return `Deleting ${student.firstName} ${student.lastName} is permanent and cannot be undone.`;
  });

  // Counted on the visible page only: the API does not expose a global multi-block total.
  readonly multiBlockCount = computed(
    () => this.students().filter((student) => this.blockNamesOf(student).length > 1).length,
  );

  readonly selectedCount = computed(() => this.selectedIds().size);
  readonly isAllSelected = computed(() => {
    const visible = this.students();
    return visible.length > 0 && visible.every((student) => this.selectedIds().has(student.id));
  });
  readonly bulkDeletionMessage = computed(
    () =>
      `Deleting ${this.selectedCount()} student${this.selectedCount() > 1 ? 's' : ''} is permanent and cannot be undone.`,
  );

  readonly totalPages = computed(() =>
    Math.max(FIRST_PAGE, Math.ceil(this.totalCount() / this.pageSize())),
  );
  readonly hasPrevious = computed(() => this.page() > FIRST_PAGE);
  readonly hasNext = computed(() => this.page() < this.totalPages());
  readonly firstItemNumber = computed(() =>
    this.totalCount() === NO_ITEMS
      ? NO_ITEMS
      : (this.page() - FIRST_PAGE) * this.pageSize() + FIRST_PAGE,
  );
  readonly lastItemNumber = computed(() =>
    Math.min(this.page() * this.pageSize(), this.totalCount()),
  );

  ngOnInit(): void {
    this.realtime.refreshOnChange(this.destroyRef, () => { this.load(); });
    const initialSearch = this.route.snapshot.queryParamMap.get(SEARCH_QUERY_PARAM)?.trim() ?? '';
    this.searchTerm.set(initialSearch);
    this.load();
    this.loadStudyBlocks();

    this.route.queryParamMap.subscribe((queryParams) => {
      const searchTerm = queryParams.get(SEARCH_QUERY_PARAM)?.trim() ?? '';
      if (searchTerm === this.searchTerm()) {
        return;
      }

      this.searchTerm.set(searchTerm);
      this.page.set(FIRST_PAGE);
      this.load();
    });
  }

  // The navbar is the only search box; clearing removes its query parameter.
  clearSearch(): void {
    this.router.navigate([], { queryParams: { [SEARCH_QUERY_PARAM]: null }, queryParamsHandling: 'merge' });
  }

  onAssignmentChange(value: string): void {
    this.assignmentFilter.set(value as AssignmentFilter);
    this.page.set(FIRST_PAGE);
    this.load();
  }

  onBlockChange(value: string): void {
    const studyBlockId = Number(value);
    this.filterBlockId.set(
      Number.isInteger(studyBlockId) && studyBlockId > 0 ? studyBlockId : null,
    );
    this.page.set(FIRST_PAGE);
    this.load();
  }

  goToPrevious(): void {
    if (this.hasPrevious()) {
      this.page.update((currentPage) => currentPage - 1);
      this.load();
    }
  }

  goToNext(): void {
    if (this.hasNext()) {
      this.page.update((currentPage) => currentPage + 1);
      this.load();
    }
  }

  openForm(): void {
    this.editingStudent.set(null);
    this.isFormOpen.set(true);
  }

  openEditForm(student: StudentResponse): void {
    this.editingStudent.set(student);
    this.isFormOpen.set(true);
  }

  openDetails(student: StudentResponse): void {
    this.router.navigate([this.studentsPath, student.id]);
  }

  closeForm(): void {
    this.isFormOpen.set(false);
  }

  onAccountSaved(message: string): void {
    this.closeForm();
    this.showToast('success', message);
    this.load();
  }

  onAccountMaybeSaved(message: string): void {
    this.closeForm();
    this.showToast('warning', message);
    this.load();
  }

  dismissToast(): void {
    this.toast.set(null);
  }

  private showToast(kind: 'success' | 'warning', message: string): void {
    this.toast.set({ kind, message });
    window.setTimeout(() => this.toast.set(null), TOAST_DURATION_MS);
  }

  deleteStudent(student: StudentResponse): void {
    this.pendingDeletion.set(student);
  }

  cancelDeletion(): void {
    this.pendingDeletion.set(null);
  }

  confirmDeletion(): void {
    const student = this.pendingDeletion();
    if (student === null) {
      return;
    }

    this.isDeleting.set(true);

    this.studentsService
      .delete(student.id)
      .pipe(
        finalize(() => {
          this.isDeleting.set(false);
          this.pendingDeletion.set(null);
        }),
      )
      .subscribe({
        next: () => {
          this.showToast('success', `${student.firstName} ${student.lastName} has been deleted.`);
          this.load();
        },
        error: () => this.errorMessage.set(DELETE_ERROR_MESSAGE),
      });
  }

  protected isSelected(student: StudentResponse): boolean {
    return this.selectedIds().has(student.id);
  }

  protected toggleSelection(student: StudentResponse): void {
    const next = new Set(this.selectedIds());
    if (next.has(student.id)) {
      next.delete(student.id);
    } else {
      next.add(student.id);
    }
    this.selectedIds.set(next);
  }

  protected toggleSelectAll(): void {
    if (this.isAllSelected()) {
      this.selectedIds.set(new Set());
      return;
    }

    this.selectedIds.set(new Set(this.students().map((student) => student.id)));
  }

  protected deleteSelected(): void {
    if (this.selectedCount() === 0) {
      return;
    }

    this.isBulkDeletePending.set(true);
  }

  protected cancelBulkDeletion(): void {
    this.isBulkDeletePending.set(false);
  }

  protected confirmBulkDeletion(): void {
    const ids = [...this.selectedIds()];
    if (ids.length === 0) {
      return;
    }

    this.isBulkDeleting.set(true);

    forkJoin(ids.map((id) => this.studentsService.delete(id)))
      .pipe(
        finalize(() => {
          this.isBulkDeleting.set(false);
          this.isBulkDeletePending.set(false);
        }),
      )
      .subscribe({
        next: () => {
          this.showToast('success', `${ids.length} student${ids.length > 1 ? 's' : ''} deleted.`);
          this.selectedIds.set(new Set());
          this.load();
        },
        error: () => {
          this.errorMessage.set(BULK_DELETE_ERROR_MESSAGE);
          this.selectedIds.set(new Set());
          this.load();
        },
      });
  }

  protected initialsOf(student: StudentResponse): string {
    const firstInitial = student.firstName.charAt(FIRST_CHARACTER_INDEX);
    const lastInitial = student.lastName.charAt(FIRST_CHARACTER_INDEX);

    return `${firstInitial}${lastInitial}`.toUpperCase();
  }

  protected blockNamesOf(student: StudentResponse): string[] {
    return [...new Set(student.assignments.map((assignment) => assignment.studyBlockName))];
  }

  private load(): void {
    this.isLoading.set(true);
    this.errorMessage.set(null);

    this.studentsService.getPage(this.buildQuery()).subscribe({
      next: (result) => {
        this.students.set(result.items);
        this.totalCount.set(result.totalCount);
        this.selectedIds.set(new Set());
        this.isLoading.set(false);
      },
      error: () => {
        this.errorMessage.set(LOAD_ERROR_MESSAGE);
        this.isLoading.set(false);
      },
    });
  }

  private loadStudyBlocks(): void {
    this.studentsService.getStudyBlocks().subscribe({
      next: (studyBlocks) => {
        this.studyBlocks.set(studyBlocks);
        if (studyBlocks.length === 0) {
          this.studentGroups.set([]);
          return;
        }

        forkJoin(
          studyBlocks.map((studyBlock) =>
            this.studentsService.getGroupsByStudyBlock(studyBlock.id),
          ),
        ).subscribe({
          next: (groupsByBlock) => this.studentGroups.set(groupsByBlock.flat()),
          error: () => this.studentGroups.set([]),
        });
      },
      error: () => {
        this.studyBlocks.set([]);
        this.studentGroups.set([]);
      },
    });
  }

  private buildQuery(): StudentListQuery {
    const filter = this.assignmentFilter();
    const studyBlockId = this.filterBlockId();

    return {
      search: this.searchTerm() || undefined,
      studyBlockIds: studyBlockId === null ? undefined : [studyBlockId],
      isAssigned: filter === 'all' ? undefined : filter === 'assigned',
      page: this.page(),
      pageSize: this.pageSize(),
    };
  }
}
