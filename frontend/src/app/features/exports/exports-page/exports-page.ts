import { HttpErrorResponse, HttpStatusCode } from '@angular/common/http';
import { DestroyRef, Component, OnInit, computed, inject, signal } from '@angular/core';
import { RealtimeService } from '../../../core/realtime/realtime.service';
import { StudentGroup, StudyBlock } from '../../groups/groups.models';
import { GroupsService } from '../../groups/groups.service';
import { ExportFormat, FilesService } from '../files.service';

type ExportScope = 'all' | 'block' | 'group';

const LOAD_ERROR = 'Unable to load blocks and groups.';

@Component({
  selector: 'app-exports-page',
  templateUrl: './exports-page.html',
  styleUrl: './exports-page.css',
})
export class ExportsPage implements OnInit {
  private readonly realtime = inject(RealtimeService);
  private readonly destroyRef = inject(DestroyRef);
  private readonly filesService = inject(FilesService);
  private readonly groupsService = inject(GroupsService);

  protected readonly blocks = signal<StudyBlock[]>([]);
  protected readonly groups = signal<StudentGroup[]>([]);
  protected readonly scope = signal<ExportScope>('all');
  protected readonly format = signal<ExportFormat>('csv');
  protected readonly blockId = signal<number | null>(null);
  protected readonly groupId = signal<number | null>(null);
  protected readonly isExporting = signal(false);
  protected readonly errorMessage = signal<string | null>(null);
  protected readonly successMessage = signal<string | null>(null);

  protected readonly canExport = computed(() => {
    switch (this.scope()) {
      case 'all':
        return true;
      case 'block':
        return this.blockId() !== null;
      default:
        return this.blockId() !== null && this.groupId() !== null;
    }
  });

  protected readonly fileName = computed(() => {
    const date = new Date().toISOString().slice(0, 10);
    return `groupswitch_${date}.${this.format()}`;
  });

  protected readonly scopeSummary = computed(() => {
    const block = this.blocks().find((candidate) => candidate.id === this.blockId());
    const group = this.groups().find((candidate) => candidate.id === this.groupId());

    switch (this.scope()) {
      case 'all':
        return 'All blocks and groups';
      case 'block':
        return block ? `${block.name} · all groups` : 'Choose a block';
      default:
        return block && group ? `${block.name} · ${group.name}` : 'Choose a block and a group';
    }
  });

  ngOnInit(): void {
    this.realtime.refreshOnChange(this.destroyRef, () => { this.groupsService.getBlocks().subscribe((blocks) => this.blocks.set(blocks)); });
    this.groupsService.getBlocks().subscribe({
      next: (blocks) => this.blocks.set(blocks),
      error: () => this.errorMessage.set(LOAD_ERROR),
    });
  }

  protected setScope(event: Event): void {
    this.scope.set((event.target as HTMLInputElement).value as ExportScope);
  }

  protected setFormat(event: Event): void {
    this.format.set((event.target as HTMLInputElement).value as ExportFormat);
  }

  protected setBlock(event: Event): void {
    const value = Number((event.target as HTMLSelectElement).value);
    this.blockId.set(value > 0 ? value : null);
    this.groupId.set(null);
    this.groups.set([]);

    if (value > 0) {
      this.groupsService.getGroups(value).subscribe({
        next: (groups) => this.groups.set(groups),
        error: () => this.errorMessage.set(LOAD_ERROR),
      });
    }
  }

  protected setGroup(event: Event): void {
    const value = Number((event.target as HTMLSelectElement).value);
    this.groupId.set(value > 0 ? value : null);
  }

  protected export(): void {
    if (!this.canExport() || this.isExporting()) {
      return;
    }

    const scope = this.scope();
    const format = this.format();
    this.isExporting.set(true);
    this.errorMessage.set(null);
    this.successMessage.set(null);

    this.filesService
      .exportGroups(format, {
        studyBlockId: scope === 'all' ? undefined : (this.blockId() ?? undefined),
        studentGroupId: scope === 'group' ? (this.groupId() ?? undefined) : undefined,
      })
      .subscribe({
        next: (file) => {
          this.download(file, this.fileName());
          this.isExporting.set(false);
          this.successMessage.set('Export generated: the file has been downloaded.');
        },
        error: (error: HttpErrorResponse) => {
          this.isExporting.set(false);
          this.errorMessage.set(this.describe(error));
        },
      });
  }

  private download(file: Blob, fileName: string): void {
    const url = URL.createObjectURL(file);
    const link = document.createElement('a');
    link.href = url;
    link.download = fileName;
    link.click();
    URL.revokeObjectURL(url);
  }

  private describe(error: HttpErrorResponse): string {
    if (error.status === 0) {
      return 'API unreachable: the export could not be generated.';
    }
    if (error.status === HttpStatusCode.Forbidden || error.status === HttpStatusCode.Unauthorized) {
      return 'Only a signed-in administrator can export.';
    }
    return 'Export generation failed.';
  }
}
