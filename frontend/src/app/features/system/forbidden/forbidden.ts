import { Component } from '@angular/core';
import { RouterLink } from '@angular/router';
import { APP_PATHS } from '../../../core/app-paths';

@Component({
  selector: 'app-forbidden',
  imports: [RouterLink],
  template: `
    <section class="forbidden card" role="alert">
      <span class="pill pill-red">Error 403</span>
      <h1>This page is restricted to the coordinator</h1>
      <p>
        Your role is verified by the server on every request. Even a direct call to the API returns
        403 Forbidden.
      </p>
      <a class="btn btn-primary" [routerLink]="dashboardPath">Back to home</a>
    </section>
  `,
  styles: `
    :host {
      display: block;
    }

    .forbidden {
      align-items: flex-start;
      max-width: 560px;
      margin: 48px auto;
      padding: 32px;
    }

    h1 {
      font-size: 22px;
    }

    p {
      margin: 0;
      font-size: 14px;
      color: var(--color-text-muted);
    }
  `,
})
export class Forbidden {
  protected readonly dashboardPath = APP_PATHS.dashboard;
}
