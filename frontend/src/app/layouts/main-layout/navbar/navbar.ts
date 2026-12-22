import { Component, ElementRef, computed, effect, inject, output, signal } from '@angular/core';
import { ChangeRequestStore } from '../../../core/requests/change-request-store';
import { Router, RouterLink } from '@angular/router';
import { Subject, forkJoin, debounceTime, distinctUntilChanged, of, switchMap, catchError } from 'rxjs';
import { GroupsService } from '../../../features/groups/groups.service';
import { StudentsService } from '../../../features/students/students.service';
import { BellIcon, ChevronDownIcon, LogOutIcon, LucideAngularModule, MenuIcon, RefreshCwIcon, SearchIcon } from 'lucide-angular';
import { HyperplanningSyncService } from '../../../core/sync/hyperplanning-sync.service';
import { APP_PATHS } from '../../../core/app-paths';
import { ROLE_LABELS } from '../../../core/auth/auth.constants';
import { LoginResponse, USER_ROLE } from '../../../core/auth/auth.models';
import { AuthService } from '../../../core/auth/auth.service';
import { REALTIME_STATUS, REALTIME_STATUS_LABELS } from '../../../core/realtime/realtime-status';
import { RealtimeService } from '../../../core/realtime/realtime.service';

const SEARCH_SHORTCUT_KEY = 'k';
const SEARCH_QUERY_PARAM = 'search';
const ESCAPE_KEY = 'Escape';
const SUGGESTION_DELAY_MS = 250;
const MIN_SUGGESTION_LENGTH = 2;
const MAX_BLOCK_SUGGESTIONS = 6;
const MAX_STUDENT_SUGGESTIONS = 5;
const MAX_GROUP_SUGGESTIONS = 5;
const BLOCK_QUERY_PARAM = 'block';
const MAX_BELL_REQUESTS = 5;

export interface SearchSuggestion {
  readonly kind: 'block' | 'group' | 'student';
  readonly blockId?: number;
  readonly id: number;
  readonly label: string;
  readonly detail: string;
}

@Component({
  selector: 'app-navbar',
  imports: [RouterLink, LucideAngularModule],
  templateUrl: './navbar.html',
  styleUrl: './navbar.css',
  host: {
    '(document:keydown)': 'onDocumentKeydown($event)',
    '(document:click)': 'onDocumentClick($event)',
  },
})
export class Navbar {
  private readonly authService = inject(AuthService);
  private readonly router = inject(Router);
  private readonly elementRef = inject<ElementRef<HTMLElement>>(ElementRef);
  private readonly groupsService = inject(GroupsService);
  private readonly studentsService = inject(StudentsService);
  private readonly typedTerms = new Subject<string>();
  private blockNames: { id: number; name: string }[] | null = null;
  private groupNames: { id: number; name: string; blockId: number; blockName: string }[] = [];

  readonly menuToggled = output<void>();

  protected readonly sync = inject(HyperplanningSyncService);

  protected readonly icons = {
    sync: RefreshCwIcon,
    menu: MenuIcon,
    search: SearchIcon,
    bell: BellIcon,
    chevron: ChevronDownIcon,
    logout: LogOutIcon,
  };

  protected readonly session = this.authService.session;
  protected readonly roleLabels = ROLE_LABELS;
  protected readonly dashboardPath = APP_PATHS.dashboard;

  private readonly realtime = inject(RealtimeService);
  protected readonly realtimeStatus = this.realtime.status;
  protected readonly realtimeLabels = REALTIME_STATUS_LABELS;
  protected readonly isRealtimeConnected = computed(() => this.realtimeStatus() === REALTIME_STATUS.Connected);

  // The bell shows the pending change requests (real data from the API).
  protected readonly requestStore = inject(ChangeRequestStore);
  protected readonly unreadNotificationCount = this.requestStore.count;
  protected readonly latestRequests = computed(() => this.requestStore.pending().slice(0, MAX_BELL_REQUESTS));
  protected readonly isNotificationMenuOpen = signal(false);
  protected readonly requestsPath = APP_PATHS.requests;
  protected readonly isUserMenuOpen = signal(false);

  protected readonly canSearch = computed(() => this.session()?.role === USER_ROLE.Admin);

  protected readonly blockSuggestions = signal<SearchSuggestion[]>([]);
  protected readonly studentSuggestions = signal<SearchSuggestion[]>([]);
  protected readonly isSuggestionPanelOpen = signal(false);
  protected readonly activeSuggestionIndex = signal(-1);
  protected readonly allSuggestions = computed(() => [...this.blockSuggestions(), ...this.studentSuggestions()]);

  constructor() {
    effect(() => {
      const role = this.session()?.role;

      // Only an administrator receives the pending-request list.
      if (role === USER_ROLE.Admin) {
        this.requestStore.start();
      } else {
        this.requestStore.stop();
      }

      // Every signed-in user gets the real-time connection.
      if (role === undefined) {
        void this.realtime.stop();
      } else {
        void this.realtime.start();
      }
    });

    this.typedTerms
      .pipe(
        debounceTime(SUGGESTION_DELAY_MS),
        distinctUntilChanged(),
        switchMap((term) =>
          term.length < MIN_SUGGESTION_LENGTH
            ? of([])
            : this.studentsService.getPage({ search: term, page: 1, pageSize: MAX_STUDENT_SUGGESTIONS }).pipe(
                switchMap((page) => of(page.items)),
                catchError(() => of([])),
              ),
        ),
      )
      .subscribe((students) => {
        this.studentSuggestions.set(
          students.map((student) => ({
            kind: 'student' as const,
            id: student.id,
            label: `${student.firstName} ${student.lastName}`,
            detail: student.studentNumber,
          })),
        );
      });
  }

  protected onSearchFocus(): void {
    this.isSuggestionPanelOpen.set(true);
    if (this.blockNames === null) {
      this.groupsService.getBlocks().subscribe({
        next: (blocks) => {
          this.blockNames = blocks;
          this.loadGroupNames(blocks);
        },
        error: () => this.blockNames = [],
      });
    }
  }

  private loadGroupNames(blocks: { id: number; name: string }[]): void {
    if (blocks.length === 0) {
      return;
    }

    forkJoin(blocks.map((block) => this.groupsService.getGroups(block.id))).subscribe({
      next: (groupsByBlock) => {
        this.groupNames = groupsByBlock.flatMap((groups, index) =>
          groups.map((group) => ({ id: group.id, name: group.name, blockId: blocks[index].id, blockName: blocks[index].name })),
        );
      },
      error: () => (this.groupNames = []),
    });
  }

  // Blocks and groups are filtered in the browser (case-insensitive); students are searched by the API.
  protected onSearchInput(term: string): void {
    const normalized = term.trim().toLowerCase();
    this.isSuggestionPanelOpen.set(true);
    this.activeSuggestionIndex.set(-1);

    const matchingBlocks = normalized.length === 0
      ? []
      : (this.blockNames ?? []).filter((block) => block.name.toLowerCase().includes(normalized));
    const matchingGroups = normalized.length === 0
      ? []
      : this.groupNames.filter((group) => `${group.blockName} ${group.name}`.toLowerCase().includes(normalized));
    this.blockSuggestions.set([
      ...matchingBlocks.slice(0, MAX_BLOCK_SUGGESTIONS).map((block) => ({
        kind: 'block' as const,
        id: block.id,
        label: block.name,
        detail: 'Block',
      })),
      ...matchingGroups.slice(0, MAX_GROUP_SUGGESTIONS).map((group) => ({
        kind: 'group' as const,
        id: group.id,
        blockId: group.blockId,
        label: group.name,
        detail: group.blockName,
      })),
    ]);

    this.studentSuggestions.set([]);
    this.typedTerms.next(normalized);
  }

  protected onSearchKeydown(event: KeyboardEvent): void {
    const count = this.allSuggestions().length;
    if (event.key === 'ArrowDown' && count > 0) {
      event.preventDefault();
      this.activeSuggestionIndex.update((index) => (index + 1) % count);
    } else if (event.key === 'ArrowUp' && count > 0) {
      event.preventDefault();
      this.activeSuggestionIndex.update((index) => (index <= 0 ? count - 1 : index - 1));
    }
  }

  protected submitSearch(searchInput: HTMLInputElement): void {
    const active = this.allSuggestions()[this.activeSuggestionIndex()];
    if (active !== undefined) {
      this.openSuggestion(active, searchInput);
      return;
    }
    this.search(searchInput);
  }

  protected openSuggestion(suggestion: SearchSuggestion, searchInput: HTMLInputElement): void {
    if (suggestion.kind === 'block') {
      this.router.navigate([APP_PATHS.groups], { queryParams: { [BLOCK_QUERY_PARAM]: suggestion.id } });
    } else if (suggestion.kind === 'group') {
      this.router.navigate([APP_PATHS.groups], { queryParams: { [BLOCK_QUERY_PARAM]: suggestion.blockId } });
    } else {
      this.router.navigate([APP_PATHS.students, suggestion.id]);
    }
    this.closeSuggestions();
    searchInput.blur();
  }

  protected closeSuggestions(): void {
    this.isSuggestionPanelOpen.set(false);
    this.activeSuggestionIndex.set(-1);
  }
  protected initialsOf(session: LoginResponse): string {
    return `${session.firstName.charAt(0)}${session.lastName.charAt(0)}`.toUpperCase();
  }

  protected toggleMenu(): void {
    this.menuToggled.emit();
  }

  protected toggleNotificationMenu(): void {
    this.isNotificationMenuOpen.update(isOpen => !isOpen);
    this.isUserMenuOpen.set(false);
  }

  protected closeNotificationMenu(): void {
    this.isNotificationMenuOpen.set(false);
  }

  protected toggleUserMenu(): void {
    this.isUserMenuOpen.update(isOpen => !isOpen);
  }

  protected search(searchInput: HTMLInputElement): void {
    const searchTerm = searchInput.value.trim();
    if (searchTerm === '') {
      return;
    }

    this.router.navigate([APP_PATHS.students], { queryParams: { [SEARCH_QUERY_PARAM]: searchTerm } });
    this.closeSuggestions();
    searchInput.blur();
  }

  protected logout(): void {
    this.isUserMenuOpen.set(false);
    this.authService.logout();
    this.router.navigateByUrl(APP_PATHS.login);
  }

  protected onDocumentKeydown(event: KeyboardEvent): void {
    if (event.key === ESCAPE_KEY) {
      this.isUserMenuOpen.set(false);
      this.closeNotificationMenu();
      this.closeSuggestions();
      return;
    }

    const isSearchShortcut = (event.ctrlKey || event.metaKey) && event.key.toLowerCase() === SEARCH_SHORTCUT_KEY;
    if (!isSearchShortcut || !this.canSearch()) {
      return;
    }

    event.preventDefault();
    this.elementRef.nativeElement.querySelector<HTMLInputElement>('#navbar-search')?.focus();
  }

  protected onDocumentClick(event: MouseEvent): void {
    const clickedTarget = event.target;
    const isInsideUserMenu = clickedTarget instanceof Node
      && this.elementRef.nativeElement.querySelector('.user')?.contains(clickedTarget);

    if (!isInsideUserMenu) {
      this.isUserMenuOpen.set(false);
    }

    const isInsideBell = clickedTarget instanceof Node
      && this.elementRef.nativeElement.querySelector('.notifications-wrap')?.contains(clickedTarget);
    if (!isInsideBell) {
      this.closeNotificationMenu();
    }

    const isInsideSearch = clickedTarget instanceof Node
      && this.elementRef.nativeElement.querySelector('.search-box')?.contains(clickedTarget);
    if (!isInsideSearch) {
      this.closeSuggestions();
    }
  }
}
