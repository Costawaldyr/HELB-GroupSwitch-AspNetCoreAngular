import { Component, computed, inject, signal } from '@angular/core';
import { ROLE_LABELS } from '../../../core/auth/auth.constants';
import { USER_ROLE } from '../../../core/auth/auth.models';
import { AuthService } from '../../../core/auth/auth.service';
import { AccountsPage } from '../../admins/accounts-page/accounts-page';
import { AiSettingsCard } from './ai-settings-card';

type SettingsTab = 'general' | 'ai' | 'accounts';

interface SettingsTabItem {
  readonly id: SettingsTab;
  readonly label: string;
  readonly adminOnly: boolean;
}

const TABS: readonly SettingsTabItem[] = [
  { id: 'general', label: 'General', adminOnly: false },
  { id: 'ai', label: 'AI analysis', adminOnly: true },
  { id: 'accounts', label: 'Accounts & roles', adminOnly: true },
];

@Component({
  selector: 'app-settings',
  imports: [AiSettingsCard, AccountsPage],
  template: `
    <section class="page">
      <header class="page-header">
        <div>
          <h1>Settings</h1>
          <p>Account, AI provider and user accounts.</p>
        </div>
      </header>

      @if (visibleTabs().length > 1) {
        <div class="tabs" role="tablist" aria-label="Settings sections">
          @for (tab of visibleTabs(); track tab.id) {
            <button
              type="button"
              role="tab"
              class="tab"
              [id]="'tab-' + tab.id"
              [class.is-active]="activeTab() === tab.id"
              [attr.aria-selected]="activeTab() === tab.id"
              [attr.aria-controls]="'panel-' + tab.id"
              (click)="select(tab.id)"
            >
              {{ tab.label }}
            </button>
          }
        </div>
      }

      <div role="tabpanel" [id]="'panel-' + activeTab()" [attr.aria-labelledby]="'tab-' + activeTab()">
        @switch (activeTab()) {
          @case ('general') {
            @if (session(); as current) {
              <section class="card account">
                <dl>
                  <dt>Name</dt>
                  <dd>{{ current.firstName }} {{ current.lastName }}</dd>
                  <dt>Username</dt>
                  <dd>{{ current.username }}</dd>
                  <dt>Role</dt>
                  <dd>{{ roleLabel() }}</dd>
                </dl>
                <p class="card-hint">The role is determined by the server from the authentication token.</p>
              </section>
            }
          }
          @case ('ai') {
            <app-ai-settings-card />
          }
          @case ('accounts') {
            <app-accounts-page />
          }
        }
      </div>
    </section>
  `,
  styles: `
    :host {
      display: block;
    }

    .account {
      max-width: 520px;
    }

    dl {
      display: grid;
      grid-template-columns: 120px 1fr;
      gap: 10px 16px;
      margin: 0;
      font-size: 14px;
    }

    dt {
      color: var(--color-text-muted);
    }

    dd {
      margin: 0;
    }

    .tabs {
      display: flex;
      gap: 4px;
      margin-bottom: 20px;
      border-bottom: 1px solid var(--color-border);
    }

    .tab {
      padding: 10px 16px;
      border: none;
      border-bottom: 3px solid transparent;
      background: transparent;
      color: var(--color-text-muted);
      font: inherit;
      font-size: 14px;
      cursor: pointer;
    }

    .tab:hover {
      color: var(--color-navy);
    }

    .tab.is-active {
      border-bottom-color: var(--color-navy);
      color: var(--color-navy);
      font-weight: 700;
    }

    .tab:focus-visible {
      outline: 2px solid var(--color-navy);
      outline-offset: -2px;
    }
  `,
})
export class Settings {
  private readonly authService = inject(AuthService);

  protected readonly session = this.authService.session;
  // Only the administrator sees the AI and accounts tabs; the API refuses everyone else anyway.
  protected readonly isAdmin = computed(() => this.session()?.role === USER_ROLE.Admin);
  protected readonly visibleTabs = computed(() => TABS.filter((tab) => !tab.adminOnly || this.isAdmin()));
  protected readonly activeTab = signal<SettingsTab>('general');
  protected readonly roleLabel = computed(() => {
    const current = this.session();
    return current === null ? '' : ROLE_LABELS[current.role];
  });

  protected select(tab: SettingsTab): void {
    this.activeTab.set(tab);
  }
}
