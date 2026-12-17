import { Component, OnInit, computed, inject, signal } from '@angular/core';
import { AccountForm } from '../account-form/account-form';
import { StudentListQuery, StudentResponse } from '../students.models';
import { StudentsService } from '../students.service';

type AssignmentFilter = 'all' | 'assigned' | 'unassigned';

const FIRST_PAGE = 1;
const DEFAULT_PAGE_SIZE = 20;
const NO_ITEMS = 0;
const FIRST_CHARACTER_INDEX = 0;
const LOAD_ERROR_MESSAGE = 'Unable to load students.';

@Component({
  selector: 'app-students-list',
  imports: [AccountForm],
  templateUrl: './students-list.html',
  styleUrl: './students-list.css',
})
export class StudentsList implements OnInit {
  private readonly studentsService = inject(StudentsService);

  readonly students = signal<StudentResponse[]>([]);
  readonly totalCount = signal(NO_ITEMS);
  readonly isLoading = signal(false);
  readonly errorMessage = signal<string | null>(null);
  readonly isFormOpen = signal(false);

  readonly assignmentFilter = signal<AssignmentFilter>('all');
  readonly page = signal(FIRST_PAGE);
  readonly pageSize = signal(DEFAULT_PAGE_SIZE);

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
    this.load();
  }

  onAssignmentChange(value: string): void {
    this.assignmentFilter.set(value as AssignmentFilter);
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
    this.isFormOpen.set(true);
  }

  closeForm(): void {
    this.isFormOpen.set(false);
  }

  onAccountSaved(): void {
    this.closeForm();
    this.load();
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
        this.isLoading.set(false);
      },
      error: () => {
        this.errorMessage.set(LOAD_ERROR_MESSAGE);
        this.isLoading.set(false);
      },
    });
  }

  private buildQuery(): StudentListQuery {
    const filter = this.assignmentFilter();

    return {
      isAssigned: filter === 'all' ? undefined : filter === 'assigned',
      page: this.page(),
      pageSize: this.pageSize(),
    };
  }
}
