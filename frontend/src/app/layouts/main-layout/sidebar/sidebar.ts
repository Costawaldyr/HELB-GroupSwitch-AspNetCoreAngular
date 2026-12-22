import { Component, computed, inject, input, output, signal } from '@angular/core';
import { Router, RouterLink, RouterLinkActive } from '@angular/router';
import {
  LogOutIcon,
  LucideAngularModule,
  PanelLeftCloseIcon,
  PanelLeftOpenIcon,
  RefreshCwIcon,
  SettingsIcon,
} from 'lucide-angular';
import { APP_PATHS } from '../../../core/app-paths';
import { USER_ROLE } from '../../../core/auth/auth.models';
import { AuthService } from '../../../core/auth/auth.service';
import { HyperplanningSyncService } from '../../../core/sync/hyperplanning-sync.service';
import { ChangeRequestStore } from '../../../core/requests/change-request-store';
import { BadgeKey, NAVIGATION_SECTIONS } from './navigation';

const COLLAPSED_STORAGE_KEY = 'groupswitch.sidebar.collapsed';

@Component({
  selector: 'app-sidebar',
  imports: [RouterLink, RouterLinkActive, LucideAngularModule],
  templateUrl: './sidebar.html',
  styleUrl: './sidebar.css',
  host: {
    '[class.is-open]': 'isOpen()',
    '[class.is-collapsed]': 'isCollapsed()',
  },
})
export class Sidebar {
  private readonly authService = inject(AuthService);
  private readonly router = inject(Router);
  protected readonly sync = inject(HyperplanningSyncService);

  readonly isOpen = input(false);
  readonly navigated = output<void>();

  // The sidebar starts collapsed; the user's last choice is remembered.
  protected readonly isCollapsed = signal(localStorage.getItem(COLLAPSED_STORAGE_KEY) !== 'false');
  protected readonly logoutIcon = LogOutIcon;
  protected readonly settingsIcon = SettingsIcon;
  protected readonly syncIcon = RefreshCwIcon;
  protected readonly collapseIcon = PanelLeftCloseIcon;
  protected readonly expandIcon = PanelLeftOpenIcon;
  protected readonly settingsPath = APP_PATHS.settings;

  protected readonly isAdmin = computed(() => this.authService.session()?.role === USER_ROLE.Admin);

  private readonly requestStore = inject(ChangeRequestStore);

  // Swap proposals have no endpoint yet, so that badge stays at 0.
  private readonly badgeCounts = computed<Record<BadgeKey, number>>(() => ({
    requests: this.requestStore.count(),
    swaps: 0,
  }));

  protected readonly visibleSections = computed(() => {
    const session = this.authService.session();
    if (session === null) {
      return [];
    }

    return NAVIGATION_SECTIONS
      .map(section => ({
        title: section.title,
        items: section.items.filter(item => item.allowedRoles.includes(session.role)),
      }))
      .filter(section => section.items.length > 0);
  });

  protected badgeFor(key: BadgeKey | undefined): number {
    return key === undefined ? 0 : this.badgeCounts()[key];
  }

  protected toggleCollapse(): void {
    this.isCollapsed.update(isCollapsed => !isCollapsed);
    localStorage.setItem(COLLAPSED_STORAGE_KEY, String(this.isCollapsed()));
  }

  protected onNavigate(): void {
    this.navigated.emit();
  }

  protected logout(): void {
    this.authService.logout();
    this.router.navigateByUrl(APP_PATHS.login);
  }
}
