import { Component, inject, signal } from '@angular/core';
import { HttpClient, HttpErrorResponse, httpResource } from '@angular/common/http';
import { TranslocoPipe } from '@jsverse/transloco';
import { LanguageService } from '../../core/language.service';
import { NewSuggestion, Suggestion } from '../../core/account.models';
import { GeoPoint, PlaceType, placeTypes } from '../../core/places.models';
import { MiniMap } from '../../shared/mini-map';

/** Suggest a place by clicking its location; an admin reviews it. Own suggestions are listed below. */
@Component({
  selector: 'app-suggest-page',
  imports: [MiniMap, TranslocoPipe],
  templateUrl: './suggest-page.html',
  styleUrl: './suggest-page.scss',
})
export class SuggestPage {
  private readonly http = inject(HttpClient);
  protected readonly language = inject(LanguageService);
  protected readonly placeTypes = placeTypes;

  protected readonly mine = httpResource<Suggestion[]>(() => '/api/suggestions/mine');
  protected readonly location = signal<GeoPoint | null>(null);
  protected readonly busy = signal(false);
  protected readonly error = signal<string | null>(null);
  protected readonly sent = signal(false);

  protected submit(form: HTMLFormElement): void {
    const location = this.location();
    if (!location) {
      this.error.set('suggest.pickLocation');
      return;
    }
    const value = (name: string) => (form.elements.namedItem(name) as HTMLInputElement).value;
    const body: NewSuggestion = {
      name: value('name'),
      description: value('description'),
      type: value('type') as PlaceType,
      latitude: location.latitude,
      longitude: location.longitude,
      language: this.language.current(),
    };

    this.busy.set(true);
    this.error.set(null);
    this.sent.set(false);
    this.http.post<Suggestion>('/api/suggestions', body).subscribe({
      next: () => {
        this.busy.set(false);
        this.sent.set(true);
        this.location.set(null);
        form.reset();
        this.mine.reload();
      },
      error: (error: HttpErrorResponse) => {
        this.busy.set(false);
        this.error.set(error.status === 400 ? 'suggest.outside' : 'errors.api');
      },
    });
  }
}
