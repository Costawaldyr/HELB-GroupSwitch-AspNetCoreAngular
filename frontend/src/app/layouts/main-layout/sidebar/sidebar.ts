import { Component, computed, inject, input, output, signal } from '@angular/core';
import { Router, RouterLink, RouterLinkActive } from '@angular/router';
import { LogOutIcon, LucideAngularModule, PanelLeftCloseIcon, PanelLeftOpenIcon } from 'lucide-angular';
import { APP_PATHS } from '../../../core/app-paths';
import { AuthService } from '../../../core/auth/auth.service';
import { NAVIGATION_SECTIONS } from './navigation';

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

  readonly isOpen = input(false);
  readonly navigated = output<void>();

  protected readonly isCollapsed = signal(false);
  protected readonly logoutIcon = LogOutIcon;
  protected readonly collapseIcon = PanelLeftCloseIcon;
  protected readonly expandIcon = PanelLeftOpenIcon;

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

  protected toggleCollapse(): void {
    this.isCollapsed.update(isCollapsed => !isCollapsed);
  }

  protected onNavigate(): void {
    this.navigated.emit();
  }

  protected logout(): void {
    this.authService.logout();
    this.router.navigateByUrl(APP_PATHS.login);
  }
}
