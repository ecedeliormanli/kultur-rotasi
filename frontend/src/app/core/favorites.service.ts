import { Injectable, computed, effect, inject, signal } from '@angular/core';
import { HttpClient } from '@angular/common/http';
import { AuthService } from './auth.service';
import { LanguageService } from './language.service';
import { PlaceSummary } from './account.models';

/** The signed-in user's favourite places, shared by the map (star button) and the favourites page. */
@Injectable({ providedIn: 'root' })
export class FavoritesService {
  private readonly http = inject(HttpClient);
  private readonly auth = inject(AuthService);
  private readonly language = inject(LanguageService);

  readonly items = signal<PlaceSummary[]>([]);
  readonly loading = signal(false);
  private readonly slugs = computed(() => new Set(this.items().map((p) => p.slug)));

  constructor() {
    // Reload on sign-in and on language change (names come translated from the API)
    effect(() => {
      const signedIn = this.auth.isSignedIn();
      this.language.current();
      if (signedIn) {
        this.reload();
      } else {
        this.items.set([]);
      }
    });
  }

  has(slug: string): boolean {
    return this.slugs().has(slug);
  }

  reload(): void {
    this.loading.set(true);
    this.http
      .get<PlaceSummary[]>('/api/me/favorites', {
        headers: { 'Accept-Language': this.language.current() },
      })
      .subscribe({
        next: (items) => {
          this.items.set(items);
          this.loading.set(false);
        },
        error: () => this.loading.set(false),
      });
  }

  toggle(slug: string): void {
    const request = this.has(slug)
      ? this.http.delete<void>(`/api/me/favorites/${encodeURIComponent(slug)}`)
      : this.http.put<void>(`/api/me/favorites/${encodeURIComponent(slug)}`, null);
    request.subscribe(() => this.reload());
  }
}
