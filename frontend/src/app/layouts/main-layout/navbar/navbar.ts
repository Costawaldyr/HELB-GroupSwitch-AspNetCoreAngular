import { Component, ElementRef, computed, inject, output, signal } from '@angular/core';
import { Router, RouterLink } from '@angular/router';
import { BellIcon, ChevronDownIcon, LogOutIcon, LucideAngularModule, MenuIcon, SearchIcon } from 'lucide-angular';
import { APP_PATHS } from '../../../core/app-paths';
import { ROLE_LABELS } from '../../../core/auth/auth.constants';
import { LoginResponse, USER_ROLE } from '../../../core/auth/auth.models';
import { AuthService } from '../../../core/auth/auth.service';
import { REALTIME_STATUS, REALTIME_STATUS_LABELS, RealtimeStatus } from '../../../core/realtime/realtime-status';

const SEARCH_SHORTCUT_KEY = 'k';
const SEARCH_QUERY_PARAM = 'search';
const ESCAPE_KEY = 'Escape';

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

  readonly menuToggled = output<void>();

  protected readonly icons = {
    menu: MenuIcon,
    search: SearchIcon,
    bell: BellIcon,
    chevron: ChevronDownIcon,
    logout: LogOutIcon,
  };

  protected readonly session = this.authService.session;
  protected readonly roleLabels = ROLE_LABELS;
  protected readonly dashboardPath = APP_PATHS.dashboard;

  protected readonly realtimeStatus = signal<RealtimeStatus>(REALTIME_STATUS.Disconnected);
  protected readonly realtimeLabels = REALTIME_STATUS_LABELS;
  protected readonly isRealtimeConnected = computed(() => this.realtimeStatus() === REALTIME_STATUS.Connected);

  protected readonly unreadNotificationCount = signal(0);
  protected readonly isUserMenuOpen = signal(false);

  protected readonly canSearch = computed(() => this.session()?.role === USER_ROLE.Admin);

  protected initialsOf(session: LoginResponse): string {
    return `${session.firstName.charAt(0)}${session.lastName.charAt(0)}`.toUpperCase();
  }

  protected toggleMenu(): void {
    this.menuToggled.emit();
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
  }
}
