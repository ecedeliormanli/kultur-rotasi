import { Injectable, computed, signal } from '@angular/core';
import { routeLimits } from './account.models';

const storageKey = 'kultur-rotasi.route-draft';

export interface DraftStop {
  slug: string;
  name: string;
  latitude: number;
  longitude: number;
}

/**
 * The route being planned. Places are added from the map ("Add to route") and the list is edited on the
 * routes page before it is saved. Kept in localStorage so the plan survives a reload.
 */
@Injectable({ providedIn: 'root' })
export class RouteDraftService {
  readonly stops = signal<DraftStop[]>(this.restore());
  readonly count = computed(() => this.stops().length);
  readonly isFull = computed(() => this.count() >= routeLimits.maxStops);

  has(slug: string): boolean {
    return this.stops().some((s) => s.slug === slug);
  }

  add(stop: DraftStop): void {
    if (this.has(stop.slug) || this.isFull()) {
      return;
    }
    this.set([...this.stops(), stop]);
  }

  remove(slug: string): void {
    this.set(this.stops().filter((s) => s.slug !== slug));
  }

  /** Moves a stop one place up (-1) or down (+1). */
  move(index: number, direction: -1 | 1): void {
    const stops = [...this.stops()];
    const target = index + direction;
    if (target < 0 || target >= stops.length) {
      return;
    }
    [stops[index], stops[target]] = [stops[target], stops[index]];
    this.set(stops);
  }

  replace(stops: DraftStop[]): void {
    this.set(stops.slice(0, routeLimits.maxStops));
  }

  clear(): void {
    this.set([]);
  }

  private set(stops: DraftStop[]): void {
    this.stops.set(stops);
    try {
      localStorage.setItem(storageKey, JSON.stringify(stops));
    } catch {
      // Private mode: the draft lasts for this visit only
    }
  }

  private restore(): DraftStop[] {
    try {
      return JSON.parse(localStorage.getItem(storageKey) ?? '[]') as DraftStop[];
    } catch {
      return [];
    }
  }
}
