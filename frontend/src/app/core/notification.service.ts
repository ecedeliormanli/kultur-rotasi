import { Injectable, effect, inject, signal } from '@angular/core';
import { Subscription } from 'rxjs';
import { AuthService } from './auth.service';
import { Suggestion } from './account.models';
import { demoEvents } from '../demo/demo-events';
import { environment } from '../../environments/environment';

export interface Toast {
  id: number;
  kind: 'suggestionCreated' | 'suggestionReviewed';
  suggestion: Suggestion;
}

/**
 * Live notifications from the API's SignalR hub while signed in: admins hear about new suggestions,
 * authors about the decision. Each event becomes a toast that closes after a few seconds.
 * In the GitHub Pages demo the same events come from the in-browser demo backend.
 */
@Injectable({ providedIn: 'root' })
export class NotificationService {
  private readonly auth = inject(AuthService);
  readonly toasts = signal<Toast[]>([]);
  private nextId = 1;

  constructor() {
    effect((onCleanup) => {
      if (!this.auth.isSignedIn()) {
        return;
      }
      const stop = environment.demo ? this.listenToDemo() : this.connect();
      onCleanup(stop);
    });
  }

  dismiss(id: number): void {
    this.toasts.update((toasts) => toasts.filter((t) => t.id !== id));
  }

  private push(kind: Toast['kind'], suggestion: Suggestion): void {
    const id = this.nextId++;
    this.toasts.update((toasts) => [...toasts, { id, kind, suggestion }]);
    setTimeout(() => this.dismiss(id), 8000);
  }

  /** The SignalR client is loaded only after sign-in, so visitors of the map do not download it. */
  private connect(): () => void {
    const connection = import('@microsoft/signalr').then(({ HubConnectionBuilder, LogLevel }) => {
      const hub = new HubConnectionBuilder()
        .withUrl('/hubs/notifications', { accessTokenFactory: () => this.auth.token() ?? '' })
        .withAutomaticReconnect()
        .configureLogging(LogLevel.Warning)
        .build();
      hub.on('suggestionCreated', (s: Suggestion) => this.push('suggestionCreated', s));
      hub.on('suggestionReviewed', (s: Suggestion) => this.push('suggestionReviewed', s));
      // Notifications are extra: if the hub cannot be reached the app works without them
      hub.start().catch(() => undefined);
      return hub;
    });
    return () => void connection.then((hub) => hub.stop());
  }

  private listenToDemo(): () => void {
    const userId = this.auth.user()?.id;
    const subscription: Subscription = demoEvents.subscribe((event) => {
      const forMe =
        event.kind === 'suggestionCreated' ? this.auth.isAdmin() : event.userId === userId;
      if (forMe) {
        this.push(event.kind, event.suggestion);
      }
    });
    return () => subscription.unsubscribe();
  }
}
