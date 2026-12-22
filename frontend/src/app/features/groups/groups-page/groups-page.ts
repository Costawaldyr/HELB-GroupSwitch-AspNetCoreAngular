import { DestroyRef, Component, OnInit, computed, inject, signal } from '@angular/core';
import { RealtimeService } from '../../../core/realtime/realtime.service';
import { FormsModule } from '@angular/forms';
import { ActivatedRoute } from '@angular/router';
import { APP_PATHS } from '../../../core/app-paths';
import { concatMap, finalize, forkJoin, from, map, toArray } from 'rxjs';
import { ConfirmDialog } from '../../../shared/confirm-dialog/confirm-dialog';
import { downloadFile, exportFileName } from '../../exports/download-file';
import { ExportFormat, ExportScope, FilesService } from '../../exports/files.service';
import { StudentGroup, StudyBlock } from '../groups.models';
import { GroupsService } from '../groups.service';

const LOAD_ERROR = 'Unable to load blocks and groups.';
const SAVE_ERROR = 'Unable to save the changes.';
const DELETE_ERROR = 'The deletion was refused. Check that the block or group is empty.';
const EXPORT_ERROR = 'The export failed. Check that you are signed in as an administrator and try again.';
const IMPORT_ERROR = 'The import failed. Nothing after the failing file was imported.';
const FIRST_BLOCK_INDEX = 0;

function importRank(file: File): number {
  const name = file.name.toLowerCase();
  return name.startsWith('groupes') ? 0 : name.startsWith('etudiants') ? 1 : 2;
}
const BLOCK_QUERY_PARAM = 'block';

@Component({
  selector: 'app-groups-page',
  imports: [ConfirmDialog, FormsModule],
  templateUrl: './groups-page.html',
  styleUrl: './groups-page.css',
})
export class GroupsPage implements OnInit {
  private readonly realtime = inject(RealtimeService);
  private readonly destroyRef = inject(DestroyRef);
  private readonly groupsService = inject(GroupsService);
  private readonly route = inject(ActivatedRoute);
  private readonly filesService = inject(FilesService);
  private requestedBlockId: number | null = null;

  protected readonly exportsPath = APP_PATHS.exports;
  protected readonly isTransferring = signal(false);
  protected readonly blocks = signal<StudyBlock[]>([]);
  protected readonly groups = signal<StudentGroup[]>([]);
  // Partial: a block id may be absent until its groups have loaded.
  protected readonly blockCounts = signal<Partial<Record<number, number>>>({});
  protected readonly blockStudents = signal<Partial<Record<number, number>>>({});
  protected readonly selectedBlockId = signal<number | null>(null);
  protected readonly isLoading = signal(true);
  protected readonly isSaving = signal(false);
  protected readonly errorMessage = signal<string | null>(null);
  protected readonly successMessage = signal<string | null>(null);
  protected readonly blockName = signal('');
  protected readonly groupName = signal('');
  protected readonly groupCapacity = signal(30);
  protected readonly isBlockFormOpen = signal(false);
  protected readonly editingBlock = signal(false);
  protected readonly editingGroupId = signal<number | null>(null);
  protected readonly isGroupFormOpen = signal(false);
  protected readonly pendingDelete = signal<{
    kind: 'block' | 'group';
    id: number;
    label: string;
  } | null>(null);

  protected readonly blockFilter = signal('');
  protected readonly filteredBlocks = computed(() => {
    const filter = this.blockFilter().trim().toLowerCase();
    return filter === ''
      ? this.blocks()
      : this.blocks().filter((block) => block.name.toLowerCase().includes(filter));
  });

  protected readonly selectedBlock = computed(
    () => this.blocks().find((block) => block.id === this.selectedBlockId()) ?? null,
  );
  protected readonly totalGroups = computed(() => this.groups().length);
  protected readonly totalCapacity = computed(() =>
    this.groups().reduce((total, group) => total + (group.capacity ?? 0), 0),
  );
  protected readonly assignedStudents = computed(() =>
    this.groups().reduce((total, group) => total + group.assignedCount, 0),
  );
  protected readonly pendingDeleteMessage = computed(() => {
    const target = this.pendingDelete();
    return target === null
      ? ''
      : `Confirm deletion of "${target.label}"? This action is permanent.`;
  });

  ngOnInit(): void {
    this.realtime.refreshOnChange(this.destroyRef, () => { this.loadBlocks(); });
    // The navbar search opens this page with ?block=<id> to jump to one block.
    this.route.queryParamMap.subscribe((params) => {
      const id = Number(params.get(BLOCK_QUERY_PARAM));
      this.requestedBlockId = Number.isInteger(id) && id > 0 ? id : null;

      const isKnownBlock = this.blocks().some((block) => block.id === this.requestedBlockId);
      if (isKnownBlock && this.requestedBlockId !== this.selectedBlockId()) {
        this.selectBlock(String(this.requestedBlockId));
        this.scrollToSelectedBlock();
      }
    });
    this.loadBlocks();
  }

  protected exportBlock(format: ExportFormat): void {
    const block = this.selectedBlock();
    if (block === null) return;
    this.export(format, { studyBlockId: block.id }, block.name);
  }

  protected exportGroup(group: StudentGroup, format: ExportFormat): void {
    const block = this.selectedBlock();
    if (block === null) return;
    this.export(format, { studyBlockId: block.id, studentGroupId: group.id }, `${block.name} ${group.name}`);
  }

  // The backend (FileManager controller) checks the admin role and builds the file; here we only download it.
  private export(format: ExportFormat, scope: ExportScope, label: string): void {
    this.errorMessage.set(null);
    this.successMessage.set(null);
    this.isTransferring.set(true);

    this.filesService
      .exportGroups(format, scope)
      .pipe(finalize(() => this.isTransferring.set(false)))
      .subscribe({
        next: (file) => {
          downloadFile(file, exportFileName(label, format));
          this.successMessage.set(`${format.toUpperCase()} export downloaded.`);
        },
        error: () => this.errorMessage.set(EXPORT_ERROR),
      });
  }

  // Files are imported in the documented order (groups, then students, then assignments), whatever the selection order.
  protected importFiles(event: Event): void {
    const input = event.target as HTMLInputElement;
    const files = Array.from(input.files ?? []).sort((first, second) => importRank(first) - importRank(second));
    input.value = '';

    const unknown = files.find((file) => this.filesService.importByFileName(file) === null);
    if (files.length === 0) return;
    if (unknown !== undefined) {
      this.errorMessage.set(`"${unknown.name}" is not recognised: name it groupes.csv, etudiants.csv or affectations.csv.`);
      return;
    }

    this.errorMessage.set(null);
    this.successMessage.set(null);
    this.isTransferring.set(true);

    from(files)
      .pipe(
        concatMap((file) => this.filesService.importByFileName(file)!.pipe(map((report) => ({ file, report })))),
        toArray(),
        finalize(() => this.isTransferring.set(false)),
      )
      .subscribe({
        next: (results) => {
          const summary = results
            .map(({ file, report }) => `${file.name}: ${report.importedCount} imported, ${report.errors.length} line(s) in error`)
            .join(' · ');
          this.successMessage.set(summary);
          this.loadBlocks();
        },
        error: () => this.errorMessage.set(IMPORT_ERROR),
      });
  }

  protected selectBlock(value: string): void {
    const id = Number(value);
    this.selectedBlockId.set(Number.isInteger(id) && id > 0 ? id : null);
    this.cancelGroupForm();
    this.loadGroups();
  }

  protected startBlockForm(): void {
    this.editingBlock.set(false);
    this.isBlockFormOpen.set(true);
    this.blockName.set('');
  }

  protected editBlock(): void {
    const block = this.selectedBlock();
    if (block === null) return;
    this.editingBlock.set(true);
    this.isBlockFormOpen.set(true);
    this.blockName.set(block.name);
  }

  protected cancelBlockForm(): void {
    this.editingBlock.set(false);
    this.isBlockFormOpen.set(false);
    this.blockName.set('');
  }

  protected saveBlock(): void {
    const name = this.blockName().trim();
    if (!name || this.isSaving()) return;

    this.isSaving.set(true);
    this.errorMessage.set(null);
    this.successMessage.set(null);
    const blockId = this.editingBlock() ? this.selectedBlockId() : null;
    const request = { name };
    const onSaved = (createdBlock?: StudyBlock): void => {
      this.isSaving.set(false);
      this.cancelBlockForm();
      this.successMessage.set(blockId === null ? 'Block added.' : 'Block updated.');
      if (createdBlock !== undefined) {
        this.blocks.update((blocks) => [...blocks, createdBlock]);
        this.selectedBlockId.set(createdBlock.id);
        this.blockCounts.update((counts) => ({ ...counts, [createdBlock.id]: 0 }));
        this.blockStudents.update((counts) => ({ ...counts, [createdBlock.id]: 0 }));
        this.loadGroups();
      } else if (blockId !== null) {
        this.blocks.update((blocks) =>
          blocks.map((block) => (block.id === blockId ? { ...block, name } : block)),
        );
      }
    };

    this.isSaving.set(true);
    if (blockId === null) {
      this.groupsService
        .createBlock(request)
        .pipe(finalize(() => this.isSaving.set(false)))
        .subscribe({
          next: (createdBlock) => onSaved(createdBlock),
          error: () => this.errorMessage.set(SAVE_ERROR),
        });
    } else {
      this.groupsService
        .updateBlock(blockId, request)
        .pipe(finalize(() => this.isSaving.set(false)))
        .subscribe({
          next: () => onSaved(),
          error: () => this.errorMessage.set(SAVE_ERROR),
        });
    }
  }

  protected openGroupForm(): void {
    this.editingGroupId.set(null);
    this.groupName.set('');
    this.groupCapacity.set(30);
    this.isGroupFormOpen.set(true);
  }

  protected editGroup(group: StudentGroup): void {
    this.editingGroupId.set(group.id);
    this.groupName.set(group.name);
    this.groupCapacity.set(group.capacity ?? 30);
    this.isGroupFormOpen.set(true);
  }

  protected cancelGroupForm(): void {
    this.isGroupFormOpen.set(false);
    this.editingGroupId.set(null);
    this.groupName.set('');
    this.groupCapacity.set(30);
  }

  protected saveGroup(): void {
    const blockId = this.selectedBlockId();
    const name = this.groupName().trim();
    const capacity = Number(this.groupCapacity());
    if (
      blockId === null ||
      !name ||
      !Number.isInteger(capacity) ||
      capacity < 1 ||
      capacity > 500 ||
      this.isSaving()
    )
      return;

    this.isSaving.set(true);
    this.errorMessage.set(null);
    this.successMessage.set(null);
    const groupId = this.editingGroupId();
    const onSaved = (createdGroup?: StudentGroup): void => {
      this.isSaving.set(false);
      if (createdGroup !== undefined) {
        this.groups.update((groups) => [...groups, createdGroup]);
      } else if (groupId !== null) {
        this.groups.update((groups) =>
          groups.map((group) => (group.id === groupId ? { ...group, name, capacity } : group)),
        );
      }
      this.cancelGroupForm();
      this.successMessage.set(groupId === null ? 'Group added.' : 'Group updated.');
    };

    this.isSaving.set(true);
    if (groupId === null) {
      this.groupsService
        .createGroup({ studyBlockId: blockId, name, capacity })
        .pipe(finalize(() => this.isSaving.set(false)))
        .subscribe({
          next: (createdGroup) => onSaved(createdGroup),
          error: () => this.errorMessage.set(SAVE_ERROR),
        });
    } else {
      this.groupsService
        .updateGroup(groupId, { name, capacity })
        .pipe(finalize(() => this.isSaving.set(false)))
        .subscribe({
          next: () => onSaved(),
          error: () => this.errorMessage.set(SAVE_ERROR),
        });
    }
  }

  protected askToDeleteGroup(group: StudentGroup): void {
    this.pendingDelete.set({ kind: 'group', id: group.id, label: group.name });
  }

  protected askToDeleteBlock(): void {
    const block = this.selectedBlock();
    if (block !== null) this.pendingDelete.set({ kind: 'block', id: block.id, label: block.name });
  }

  protected cancelDelete(): void {
    this.pendingDelete.set(null);
  }

  protected confirmDelete(): void {
    const target = this.pendingDelete();
    if (target === null || this.isSaving()) return;

    this.isSaving.set(true);
    this.errorMessage.set(null);
    const operation =
      target.kind === 'group'
        ? this.groupsService.deleteGroup(target.id)
        : this.groupsService.deleteBlock(target.id);
    operation.pipe(finalize(() => this.isSaving.set(false))).subscribe({
      next: () => {
        this.pendingDelete.set(null);
        this.successMessage.set(target.kind === 'group' ? 'Group deleted.' : 'Block deleted.');
        if (target.kind === 'group') {
          this.groups.update((groups) => groups.filter((group) => group.id !== target.id));
          this.loadBlockSummaries();
        } else {
          const remainingBlocks = this.blocks().filter((block) => block.id !== target.id);
          this.blocks.set(remainingBlocks);
          this.blockCounts.update((counts) => {
            const next = { ...counts };
            delete next[target.id];
            return next;
          });
          this.blockStudents.update((counts) => {
            const next = { ...counts };
            delete next[target.id];
            return next;
          });
          this.selectedBlockId.set(remainingBlocks[FIRST_BLOCK_INDEX]?.id ?? null);
          this.loadGroups();
        }
      },
      error: () => {
        this.pendingDelete.set(null);
        this.errorMessage.set(DELETE_ERROR);
      },
    });
  }

  protected capacityPercent(group: StudentGroup): number {
    if (group.capacity === null || group.capacity <= 0) return 0;
    return Math.min(100, (group.assignedCount / group.capacity) * 100);
  }

  private loadBlocks(): void {
    this.isLoading.set(true);
    this.groupsService.getBlocks().subscribe({
      next: (blocks) => {
        this.blocks.set(blocks);
        this.loadBlockSummaries();
        const existingId = this.requestedBlockId ?? this.selectedBlockId();
        const selection = blocks.some((block) => block.id === existingId)
          ? existingId
          : (blocks[FIRST_BLOCK_INDEX]?.id ?? null);
        this.selectedBlockId.set(selection);
        this.loadGroups();
        this.scrollToSelectedBlock();
      },
      error: () => {
        this.errorMessage.set(LOAD_ERROR);
        this.isLoading.set(false);
      },
    });
  }

  private scrollToSelectedBlock(): void {
    window.setTimeout(() =>
      document.querySelector('.block-card.is-selected')?.scrollIntoView({ block: 'nearest' }),
    );
  }

  private loadBlockSummaries(): void {
    const blocks = this.blocks();
    if (blocks.length === 0) {
      this.blockCounts.set({});
      this.blockStudents.set({});
      return;
    }

    forkJoin(blocks.map((block) => this.groupsService.getGroups(block.id))).subscribe({
      next: (groupsByBlock) => {
        const groupCounts: Record<number, number> = {};
        const studentCounts: Record<number, number> = {};
        blocks.forEach((block, index) => {
          const blockGroups = groupsByBlock[index];
          groupCounts[block.id] = blockGroups.length;
          studentCounts[block.id] = blockGroups.reduce(
            (total, group) => total + group.assignedCount,
            0,
          );
        });
        this.blockCounts.set(groupCounts);
        this.blockStudents.set(studentCounts);
      },
      error: () => {
        this.blockCounts.set({});
        this.blockStudents.set({});
      },
    });
  }

  private loadGroups(): void {
    const blockId = this.selectedBlockId();
    if (blockId === null) {
      this.groups.set([]);
      this.isLoading.set(false);
      return;
    }

    this.isLoading.set(true);
    this.groupsService.getGroups(blockId).subscribe({
      next: (groups) => {
        this.groups.set(groups);
        this.isLoading.set(false);
      },
      error: () => {
        this.groups.set([]);
        this.errorMessage.set(LOAD_ERROR);
        this.isLoading.set(false);
      },
    });
  }
}
