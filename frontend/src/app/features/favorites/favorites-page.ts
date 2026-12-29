import { Component, inject } from '@angular/core';
import { RouterLink } from '@angular/router';
import { TranslocoPipe } from '@jsverse/transloco';
import { FavoritesService } from '../../core/favorites.service';
import { RouteDraftService } from '../../core/route-draft.service';
import { PlaceSummary } from '../../core/account.models';
import { placeTypeColors } from '../../core/places.models';

@Component({
  selector: 'app-favorites-page',
  imports: [RouterLink, TranslocoPipe],
  templateUrl: './favorites-page.html',
  styleUrl: './favorites-page.scss',
})
export class FavoritesPage {
  protected readonly favorites = inject(FavoritesService);
  protected readonly draft = inject(RouteDraftService);
  protected readonly placeTypeColors = placeTypeColors;

  protected addToRoute(place: PlaceSummary): void {
    const { slug, name, latitude, longitude } = place;
    this.draft.add({ slug, name, latitude, longitude });
  }

  /** All favourites become the route plan, so a trip can start from the saved places. */
  protected planAll(): void {
    for (const place of this.favorites.items()) {
      this.addToRoute(place);
    }
  }
}
