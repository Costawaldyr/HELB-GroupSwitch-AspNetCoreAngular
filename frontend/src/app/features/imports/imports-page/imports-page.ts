import { HttpErrorResponse, HttpStatusCode } from '@angular/common/http';
import { Component, computed, inject, signal } from '@angular/core';
import { Observable } from 'rxjs';
import { CsvImportReport, FilesService } from '../../exports/files.service';

const BYTES_PER_KILOBYTE = 1024;
const MAX_FILE_BYTES = 5 * 1024 * 1024;

// One CSV file the coordinator can import. Files must be imported in the order of the list.
interface ImportSlot {
  readonly key: 'groups' | 'students' | 'assignments';
  readonly fileName: string;
  readonly header: string;
  readonly note: string;
  readonly send: (file: File) => Observable<CsvImportReport>;
}

@Component({
  selector: 'app-imports-page',
  templateUrl: './imports-page.html',
  styleUrl: './imports-page.css',
})
export class ImportsPage {
  private readonly filesService = inject(FilesService);

  protected readonly slots: readonly ImportSlot[] = [
    {
      key: 'groups',
      fileName: 'groupes.csv',
      header: 'Bloc;CodeGroupe;Nom;Capacite',
      note: 'Creates or updates the group (CodeGroupe) of the given block. The block must exist.',
      send: (file) => this.filesService.importGroups(file),
    },
    {
      key: 'students',
      fileName: 'etudiants.csv',
      header: 'Matricule;Nom;Prenom;Email;Categories',
      note: 'Categories separated by "|". The account is created without a usable password (username = email).',
      send: (file) => this.filesService.importStudents(file),
    },
    {
      key: 'assignments',
      fileName: 'affectations.csv',
      header: 'Matricule;Bloc;CodeGroupe',
      note: 'The student, the block and the group must already exist.',
      send: (file) => this.filesService.importAssignments(file),
    },
  ];

  protected readonly files = signal<Partial<Record<ImportSlot['key'], File>>>({});
  protected readonly reports = signal<Partial<Record<ImportSlot['key'], CsvImportReport>>>({});
  protected readonly errors = signal<Partial<Record<ImportSlot['key'], string>>>({});
  protected readonly importingKey = signal<ImportSlot['key'] | null>(null);
  protected readonly canImportAny = computed(
    () => this.importingKey() === null && this.slots.some((slot) => this.files()[slot.key] !== undefined),
  );

  protected readonly reportedSlots = computed(() =>
    this.slots.filter((slot) => this.reports()[slot.key] !== undefined),
  );
  protected readonly totalImported = computed(() =>
    this.reportedSlots().reduce((sum, slot) => sum + (this.reports()[slot.key]?.importedCount ?? 0), 0),
  );
  protected readonly errorRows = computed(() =>
    this.reportedSlots().flatMap((slot) =>
      (this.reports()[slot.key]?.errors ?? []).map((error) => ({
        fileName: slot.fileName,
        lineNumber: error.lineNumber,
        message: error.message,
      })),
    ),
  );
  protected readonly totalErrors = computed(() => this.errorRows().length);

  protected onFileChosen(slot: ImportSlot, event: Event): void {
    const input = event.target as HTMLInputElement;
    const chosen = input.files?.item(0) ?? null;

    this.setReport(slot.key, undefined);
    this.setError(slot.key, undefined);

    if (chosen !== null && chosen.size > MAX_FILE_BYTES) {
      this.setFile(slot.key, undefined);
      this.setError(slot.key, 'The file exceeds the maximum size of 5 MB.');
      return;
    }

    this.setFile(slot.key, chosen ?? undefined);
  }

  protected sizeLabel(file: File): string {
    return `${Math.max(1, Math.round(file.size / BYTES_PER_KILOBYTE))} KB`;
  }

  protected importAll(): void {
    const next = this.slots.find((slot) => this.files()[slot.key] !== undefined && this.reports()[slot.key] === undefined);
    if (next === undefined || this.importingKey() !== null) {
      return;
    }
    this.importSlot(next, true);
  }

  protected importOne(slot: ImportSlot): void {
    if (this.importingKey() === null) {
      this.importSlot(slot, false);
    }
  }

  private importSlot(slot: ImportSlot, continueWithNext: boolean): void {
    const chosen = this.files()[slot.key];
    if (chosen === undefined) {
      return;
    }

    this.importingKey.set(slot.key);
    this.setError(slot.key, undefined);
    this.setReport(slot.key, undefined);

    slot.send(chosen).subscribe({
      next: (report) => {
        this.setReport(slot.key, report);
        this.importingKey.set(null);
        if (continueWithNext) {
          this.importAll();
        }
      },
      error: (error: HttpErrorResponse) => {
        this.importingKey.set(null);
        this.setError(slot.key, this.describe(error));
      },
    });
  }

  private setFile(key: ImportSlot['key'], file: File | undefined): void {
    this.files.update((current) => ({ ...current, [key]: file }));
  }

  private setReport(key: ImportSlot['key'], report: CsvImportReport | undefined): void {
    this.reports.update((current) => ({ ...current, [key]: report }));
  }

  private setError(key: ImportSlot['key'], message: string | undefined): void {
    this.errors.update((current) => ({ ...current, [key]: message }));
  }

  // The API answers 400 with a ProblemDetails when the header or the file is invalid.
  private describe(error: HttpErrorResponse): string {
    if (error.status === 0) {
      return 'API unreachable: the file could not be sent.';
    }
    if (error.status === HttpStatusCode.Forbidden || error.status === HttpStatusCode.Unauthorized) {
      return 'Only a signed-in administrator can import a file.';
    }
    if (error.status === HttpStatusCode.BadRequest) {
      const detail = typeof error.error?.detail === 'string' ? error.error.detail : null;
      const text = typeof error.error === 'string' ? error.error : null;
      return detail ?? text ?? 'The file is invalid. Check the header and the CSV format.';
    }
    return 'The import failed.';
  }
}
