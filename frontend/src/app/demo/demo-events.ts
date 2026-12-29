import { Subject } from 'rxjs';
import { Suggestion } from '../core/account.models';

/** Stands in for the SignalR hub in the GitHub Pages demo: the demo backend raises the same events. */
export const demoEvents = new Subject<{
  kind: 'suggestionCreated' | 'suggestionReviewed';
  userId: number;
  suggestion: Suggestion;
}>();

/** The demo admin account, shown on the login page of the demo. */
export const demoAdmin = { email: 'admin@demo.kultur-rotasi', password: 'demo1234' };
