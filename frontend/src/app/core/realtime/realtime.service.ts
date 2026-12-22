import { DestroyRef, Injectable, inject, signal } from '@angular/core';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { HubConnection, HubConnectionBuilder } from '@microsoft/signalr';
import { Subject, debounceTime, filter, merge } from 'rxjs';
import { API_URL } from '../api-config';
import { AuthService } from '../auth/auth.service';
import { REALTIME_STATUS, RealtimeStatus } from './realtime-status';

const HUB_URL = `${API_URL}/hubs/notifications`;
const REQUESTS_CHANGED_EVENT = 'requestsChanged';
const DATA_CHANGED_EVENT = 'dataChanged';
const RETRY_DELAY_MS = 5_000;
const REFRESH_DEBOUNCE_MS = 300;

// One SignalR connection per signed-in user. The server only says "requests changed": screens reload their data.
@Injectable({ providedIn: 'root' })
export class RealtimeService {
  private readonly authService = inject(AuthService);
  private connection: HubConnection | null = null;
  private readonly changes = new Subject<void>();

  readonly status = signal<RealtimeStatus>(REALTIME_STATUS.Disconnected);
  readonly requestsChanged$ = this.changes.asObservable();
  private readonly dataChanges = new Subject<string>();
  // Emits the name of the changed entity (the API controller) after any successful write.
  readonly dataChanged$ = this.dataChanges.asObservable();

  // Calls reload() shortly after any change (request or data), once per burst, until the owner is destroyed.
  refreshOnChange(destroyRef: DestroyRef, reload: () => void, entities: readonly string[] = []): void {
    const dataEvents = this.dataChanges.pipe(filter(entity => entities.length === 0 || entities.includes(entity)));
    merge(this.changes, dataEvents)
      .pipe(debounceTime(REFRESH_DEBOUNCE_MS), takeUntilDestroyed(destroyRef))
      .subscribe(() => reload());
  }

  async start(): Promise<void> {
    if (this.connection !== null || this.authService.session() === null) {
      return;
    }

    const connection = new HubConnectionBuilder()
      .withUrl(HUB_URL, { accessTokenFactory: () => this.authService.session()?.token ?? '' })
      .withAutomaticReconnect()
      .build();

    // Handlers are registered before start(), as the Microsoft documentation requires.
    connection.on(REQUESTS_CHANGED_EVENT, () => this.changes.next());
    connection.on(DATA_CHANGED_EVENT, (entity: string) => this.dataChanges.next(entity));
    connection.onreconnecting(() => this.status.set(REALTIME_STATUS.Disconnected));
    connection.onreconnected(() => {
      this.status.set(REALTIME_STATUS.Connected);
      this.changes.next();
    });
    connection.onclose(() => this.status.set(REALTIME_STATUS.Disconnected));

    this.connection = connection;

    try {
      await connection.start();
      this.status.set(REALTIME_STATUS.Connected);
    } catch {
      // withAutomaticReconnect() does not retry the first start(): try again later.
      this.connection = null;
      this.status.set(REALTIME_STATUS.Disconnected);
      window.setTimeout(() => void this.start(), RETRY_DELAY_MS);
    }
  }

  async stop(): Promise<void> {
    const connection = this.connection;
    this.connection = null;
    this.status.set(REALTIME_STATUS.Disconnected);

    if (connection !== null) {
      await connection.stop();
    }
  }
}
