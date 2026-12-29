import { Component, inject, signal } from '@angular/core';
import { HttpClient, httpResource } from '@angular/common/http';
import { TranslocoPipe } from '@jsverse/transloco';
import { Suggestion, SuggestionStatus } from '../../core/account.models';
import { MiniMap } from '../../shared/mini-map';

/** Admin review: suggestions by status, the selected one on the map, approve or reject with a reason. */
@Component({
  selector: 'app-admin-page',
  imports: [MiniMap, TranslocoPipe],
  templateUrl: './admin-page.html',
  styleUrl: './admin-page.scss',
})
export class AdminPage {
  private readonly http = inject(HttpClient);
  protected readonly statuses: SuggestionStatus[] = ['Pending', 'Approved', 'Rejected'];

  protected readonly status = signal<SuggestionStatus>('Pending');
  protected readonly selected = signal<Suggestion | null>(null);
  protected readonly error = signal(false);
  protected readonly suggestions = httpResource<Suggestion[]>(() => ({
    url: '/api/admin/suggestions',
    params: { status: this.status() },
  }));

  protected approve(suggestion: Suggestion): void {
    this.review(suggestion, 'approve', null);
  }

  protected reject(suggestion: Suggestion, reason: string): void {
    if (reason.trim()) {
      this.review(suggestion, 'reject', { reason });
    }
  }

  private review(suggestion: Suggestion, action: 'approve' | 'reject', body: object | null): void {
    this.error.set(false);
    this.http.post(`/api/admin/suggestions/${suggestion.id}/${action}`, body).subscribe({
      next: () => {
        this.selected.set(null);
        this.suggestions.reload();
      },
      error: () => this.error.set(true),
    });
  }
}
