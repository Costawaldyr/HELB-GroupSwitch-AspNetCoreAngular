import { HttpErrorResponse } from '@angular/common/http';
import { DestroyRef, Component, OnInit, computed, inject, signal } from '@angular/core';
import { RealtimeService } from '../../../core/realtime/realtime.service';
import { CategoriesService, VirtualCategoryDto } from '../categories.service';

const LOAD_ERROR = 'Unable to load the categories.';
const SAVE_ERROR = 'The category could not be saved.';

@Component({
  selector: 'app-categories-page',
  templateUrl: './categories-page.html',
  styleUrl: './categories-page.css',
})
export class CategoriesPage implements OnInit {
  private readonly realtime = inject(RealtimeService);
  private readonly destroyRef = inject(DestroyRef);
  private readonly categoriesService = inject(CategoriesService);

  protected readonly categories = signal<readonly VirtualCategoryDto[]>([]);
  protected readonly isLoading = signal(true);
  protected readonly errorMessage = signal<string | null>(null);
  protected readonly newCode = signal('');
  protected readonly newName = signal('');
  protected readonly editingId = signal<number | null>(null);
  protected readonly editingName = signal('');
  protected readonly canCreate = computed(() => this.newCode().trim() !== '' && this.newName().trim() !== '');

  protected readonly examples: readonly { code: string; name: string }[] = [
    { code: 'WORKING', name: 'Working student' },
    { code: 'SPECIAL', name: 'Special arrangements' },
    { code: 'REPEAT', name: 'Repeating student' },
    { code: 'ERASMUS', name: 'Exchange student' },
    { code: 'ATHLETE', name: 'High-level athlete' },
  ];

  protected useExample(example: { code: string; name: string }): void {
    this.newCode.set(example.code);
    this.newName.set(example.name);
  }

  ngOnInit(): void {
    this.realtime.refreshOnChange(this.destroyRef, () => { this.load(); });
    this.load();
  }

  protected onInput(target: 'code' | 'name' | 'edit', event: Event): void {
    const value = (event.target as HTMLInputElement).value;
    (target === 'code' ? this.newCode : target === 'name' ? this.newName : this.editingName).set(value);
  }

  protected create(): void {
    if (!this.canCreate()) {
      return;
    }

    this.errorMessage.set(null);
    this.categoriesService.create(this.newCode().trim(), this.newName().trim()).subscribe({
      next: () => {
        this.newCode.set('');
        this.newName.set('');
        this.load();
      },
      error: (error: HttpErrorResponse) => this.errorMessage.set(this.describe(error)),
    });
  }

  protected startEdit(category: VirtualCategoryDto): void {
    this.editingId.set(category.id);
    this.editingName.set(category.name);
  }

  protected cancelEdit(): void {
    this.editingId.set(null);
  }

  protected saveEdit(category: VirtualCategoryDto): void {
    const name = this.editingName().trim();
    if (name === '') {
      return;
    }

    this.errorMessage.set(null);
    this.categoriesService.rename(category.id, name).subscribe({
      next: () => {
        this.editingId.set(null);
        this.load();
      },
      error: (error: HttpErrorResponse) => this.errorMessage.set(this.describe(error)),
    });
  }

  protected remove(category: VirtualCategoryDto): void {
    this.errorMessage.set(null);
    this.categoriesService.remove(category.id).subscribe({
      next: () => this.load(),
      error: (error: HttpErrorResponse) => this.errorMessage.set(this.describe(error)),
    });
  }

  private load(): void {
    this.categoriesService.getAll().subscribe({
      next: (categories) => {
        this.categories.set(categories);
        this.isLoading.set(false);
      },
      error: () => {
        this.errorMessage.set(LOAD_ERROR);
        this.isLoading.set(false);
      },
    });
  }

  // The API explains a refusal in the title of its ProblemDetails (duplicate code, category still used…).
  private describe(error: HttpErrorResponse): string {
    return typeof error.error?.title === 'string' ? error.error.title : SAVE_ERROR;
  }
}
