import { Injectable, computed, signal } from '@angular/core';
import { routeLimits } from './account.models';

const storageKey = 'kultur-rotasi.route-draft';

export interface DraftStop {
  slug: string;
  name: string;
  latitude: number;
  longitude: number;
}

interface Draft {
  /** The saved route being edited, or null for a new one. */
  routeId: number | null;
  name: string;
  stops: DraftStop[];
}

/**
 * The route being planned. Places are added from the map ("Add to route") and the list is edited on the
 * routes page before it is saved. Kept in localStorage so the plan survives navigation and reloads.
 */
@Injectable({ providedIn: 'root' })
export class RouteDraftService {
  private readonly draft = signal<Draft>(this.restore());
  readonly routeId = computed(() => this.draft().routeId);
  readonly name = computed(() => this.draft().name);
  readonly stops = computed(() => this.draft().stops);
  readonly count = computed(() => this.stops().length);
  readonly isFull = computed(() => this.count() >= routeLimits.maxStops);

  has(slug: string): boolean {
    return this.stops().some((s) => s.slug === slug);
  }

  add(stop: DraftStop): void {
    if (this.has(stop.slug) || this.isFull()) {
      return;
    }
    this.update({ stops: [...this.stops(), stop] });
  }

  remove(slug: string): void {
    this.update({ stops: this.stops().filter((s) => s.slug !== slug) });
  }

  rename(name: string): void {
    this.update({ name });
  }

  /** Moves a stop one place up (-1) or down (+1). */
  move(index: number, direction: -1 | 1): void {
    const stops = [...this.stops()];
    const target = index + direction;
    if (target < 0 || target >= stops.length) {
      return;
    }
    [stops[index], stops[target]] = [stops[target], stops[index]];
    this.update({ stops });
  }

  /** Starts editing a saved route. */
  load(routeId: number, name: string, stops: DraftStop[]): void {
    this.update({ routeId, name, stops });
  }

  clear(): void {
    this.update({ routeId: null, name: '', stops: [] });
  }

  private update(change: Partial<Draft>): void {
    this.draft.update((draft) => ({ ...draft, ...change }));
    try {
      localStorage.setItem(storageKey, JSON.stringify(this.draft()));
    } catch {
      // Private mode: the draft lasts for this visit only
    }
  }

  private restore(): Draft {
    const empty: Draft = { routeId: null, name: '', stops: [] };
    try {
      return { ...empty, ...(JSON.parse(localStorage.getItem(storageKey) ?? '{}') as Draft) };
    } catch {
      return empty;
    }
  }
}
