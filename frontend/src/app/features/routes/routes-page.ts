import { Component, computed, inject, signal } from '@angular/core';
import { HttpClient, httpResource } from '@angular/common/http';
import { RouterLink } from '@angular/router';
import { TranslocoPipe } from '@jsverse/transloco';
import { Observable } from 'rxjs';
import { LanguageService } from '../../core/language.service';
import { RouteDraftService } from '../../core/route-draft.service';
import { RouteDetails, RouteSummary, routeLimits } from '../../core/account.models';
import { MiniMap } from '../../shared/mini-map';

/**
 * Route planner: the plan on the left (stops in visiting order), the route on the map on the right,
 * and the saved routes below. Distances and the optimised order come from the API.
 */
@Component({
  selector: 'app-routes-page',
  imports: [MiniMap, RouterLink, TranslocoPipe],
  templateUrl: './routes-page.html',
  styleUrl: './routes-page.scss',
})
export class RoutesPage {
  private readonly http = inject(HttpClient);
  private readonly language = inject(LanguageService);
  protected readonly draft = inject(RouteDraftService);
  protected readonly limits = routeLimits;

  protected readonly saved = httpResource<RouteSummary[]>(() => '/api/routes');

  /** The API's last answer for the route being edited: leg distances and total. */
  protected readonly calculated = signal<RouteDetails | null>(null);
  protected readonly busy = signal(false);
  protected readonly error = signal(false);

  /** Leg distances are shown while the plan still matches what the API last calculated. */
  protected readonly legs = computed(() => {
    const route = this.calculated();
    const slugs = this.draft.stops().map((s) => s.slug);
    const matches =
      route &&
      route.stops.length === slugs.length &&
      route.stops.every((s, i) => s.place.slug === slugs[i]);
    return matches ? route : null;
  });

  protected readonly canSave = computed(
    () =>
      this.draft.name().trim().length > 0 &&
      this.draft.count() >= routeLimits.minStops &&
      !this.busy(),
  );

  constructor() {
    // Coming back to a saved route that is being edited: fetch its distances again
    const routeId = this.draft.routeId();
    if (routeId) {
      this.open(routeId);
    }
  }

  protected open(id: number): void {
    this.run(this.http.get<RouteDetails>(`/api/routes/${id}`, this.headers()));
  }

  protected save(): void {
    const body = {
      name: this.draft.name().trim(),
      placeSlugs: this.draft.stops().map((s) => s.slug),
    };
    const id = this.draft.routeId();
    this.run(
      id
        ? this.http.put<RouteDetails>(`/api/routes/${id}`, body, this.headers())
        : this.http.post<RouteDetails>('/api/routes', body, this.headers()),
    );
  }

  protected optimize(): void {
    this.run(
      this.http.post<RouteDetails>(
        `/api/routes/${this.draft.routeId()}/optimize`,
        null,
        this.headers(),
      ),
    );
  }

  protected remove(id: number): void {
    this.http.delete(`/api/routes/${id}`).subscribe(() => {
      if (this.draft.routeId() === id) {
        this.startNew();
      }
      this.saved.reload();
    });
  }

  protected startNew(): void {
    this.calculated.set(null);
    this.draft.clear();
  }

  /** Every call answers with the full route; it becomes the plan shown on the page. */
  private run(request: Observable<RouteDetails>): void {
    this.busy.set(true);
    this.error.set(false);
    request.subscribe({
      next: (route) => {
        this.calculated.set(route);
        this.draft.load(
          route.id,
          route.name,
          route.stops.map(({ place }) => ({
            slug: place.slug,
            name: place.name,
            latitude: place.latitude,
            longitude: place.longitude,
          })),
        );
        this.busy.set(false);
        this.saved.reload();
      },
      error: () => {
        this.busy.set(false);
        this.error.set(true);
      },
    });
  }

  private headers() {
    return { headers: { 'Accept-Language': this.language.current() } };
  }
}
