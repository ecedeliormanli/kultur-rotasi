import {
  AuthResult,
  PlaceSummary,
  RouteDetails,
  RouteRequest,
  RouteSummary,
  Suggestion,
  SuggestionStatus,
  User,
  routeLimits,
} from '../core/account.models';
import { PlaceType } from '../core/places.models';
import { DemoApi, fold, haversineKm } from './demo-api';
import { demoAdmin, demoEvents } from './demo-events';

const storageKey = 'kultur-rotasi.demo-data';

interface DemoUser extends User {
  /** Demo only: kept in this browser's localStorage and never sent anywhere. The real API stores a PBKDF2 hash. */
  password: string;
}

interface DemoRoute {
  id: number;
  userId: number;
  name: string;
  slugs: string[];
  updatedAt: string;
}

interface DemoSuggestion extends Suggestion {
  userId: number;
  description: string;
}

interface DemoData {
  nextId: number;
  users: DemoUser[];
  favorites: { userId: number; slug: string }[];
  routes: DemoRoute[];
  suggestions: DemoSuggestion[];
}

/** Thrown for an error answer: the interceptor turns it into an HttpErrorResponse. */
export class DemoError extends Error {
  constructor(
    readonly status: number,
    readonly title: string,
  ) {
    super(title);
  }
}

/**
 * In-browser stand-in for the account endpoints of the API (sign-in, favourites, routes, suggestions),
 * used only by the GitHub Pages demo. Data lives in localStorage, so it stays on the visitor's machine.
 * Rules mirror the backend: same validation limits, same status codes, users see only their own data.
 */
export class DemoBackend {
  private readonly data: DemoData = this.load();

  constructor(private readonly api: DemoApi) {
    // Places approved in earlier visits
    for (const s of this.data.suggestions.filter((s) => s.status === 'Approved')) {
      this.addPlace(s);
    }
  }

  register(body: { displayName: string; email: string; password: string }): AuthResult {
    const email = body.email?.trim().toLowerCase() ?? '';
    if (!/^[^@\s]+@[^@\s]+$/.test(email) || !body.displayName?.trim()) {
      throw new DemoError(400, 'One or more validation errors occurred.');
    }
    if (!/^(?=.*[A-Za-z])(?=.*\d).{8,128}$/.test(body.password ?? '')) {
      throw new DemoError(400, 'Password must have at least 8 characters, a letter and a digit.');
    }
    if (this.data.users.some((u) => u.email === email)) {
      throw new DemoError(409, 'This e-mail address is already registered.');
    }
    const user: DemoUser = {
      id: this.data.nextId++,
      email,
      displayName: body.displayName.trim(),
      role: 'User',
      password: body.password,
    };
    this.data.users.push(user);
    this.save();
    return this.signIn(user);
  }

  login(body: { email: string; password: string }): AuthResult {
    const email = body.email?.trim().toLowerCase();
    const user = this.data.users.find((u) => u.email === email && u.password === body.password);
    if (!user) {
      throw new DemoError(401, 'E-mail or password is wrong.');
    }
    return this.signIn(user);
  }

  me(token: string | null): User {
    const { id, email, displayName, role } = this.user(token);
    return { id, email, displayName, role };
  }

  favorites(token: string | null, language: string): PlaceSummary[] {
    const userId = this.user(token).id;
    return this.data.favorites
      .filter((f) => f.userId === userId)
      .reverse()
      .map((f) => this.api.summary(f.slug, language))
      .filter((p): p is PlaceSummary => p !== null);
  }

  setFavorite(token: string | null, slug: string, on: boolean): void {
    const userId = this.user(token).id;
    this.data.favorites = this.data.favorites.filter(
      (f) => !(f.userId === userId && f.slug === slug),
    );
    if (on) {
      this.placeOrThrow(slug, 'tr');
      this.data.favorites.push({ userId, slug });
    }
    this.save();
  }

  routes(token: string | null): RouteSummary[] {
    const userId = this.user(token).id;
    return this.data.routes
      .filter((r) => r.userId === userId)
      .sort((a, b) => b.updatedAt.localeCompare(a.updatedAt))
      .map((r) => {
        const details = this.details(r, 'tr');
        return {
          id: r.id,
          name: r.name,
          stopCount: r.slugs.length,
          totalDistanceKm: details.totalDistanceKm,
          updatedAt: r.updatedAt,
        };
      });
  }

  route(token: string | null, id: number, language: string): RouteDetails {
    return this.details(this.ownRoute(token, id), language);
  }

  saveRoute(
    token: string | null,
    id: number | null,
    body: RouteRequest,
    language: string,
  ): RouteDetails {
    const userId = this.user(token).id;
    const slugs = body.placeSlugs ?? [];
    if (
      !body.name?.trim() ||
      slugs.length < routeLimits.minStops ||
      slugs.length > routeLimits.maxStops
    ) {
      throw new DemoError(
        400,
        `A route needs a name and ${routeLimits.minStops}–${routeLimits.maxStops} stops.`,
      );
    }
    if (new Set(slugs).size !== slugs.length) {
      throw new DemoError(400, 'A place can be on a route only once.');
    }
    slugs.forEach((slug) => this.placeOrThrow(slug, language));

    const route =
      id === null
        ? { id: this.data.nextId++, userId, name: '', slugs: [], updatedAt: '' }
        : this.ownRoute(token, id);
    route.name = body.name.trim();
    route.slugs = [...slugs];
    route.updatedAt = new Date().toISOString();
    if (id === null) {
      this.data.routes.push(route);
    }
    this.save();
    return this.details(route, language);
  }

  /** Nearest neighbour from the first stop, like RoutePlanner in the backend. */
  optimizeRoute(token: string | null, id: number, language: string): RouteDetails {
    const route = this.ownRoute(token, id);
    const remaining = route.slugs.map((slug) => this.placeOrThrow(slug, language));
    const order = [remaining.shift()!];
    while (remaining.length) {
      const current = order.at(-1)!;
      remaining.sort((a, b) => distance(current, a) - distance(current, b));
      order.push(remaining.shift()!);
    }
    return this.saveRoute(
      token,
      id,
      { name: route.name, placeSlugs: order.map((p) => p.slug) },
      language,
    );
  }

  deleteRoute(token: string | null, id: number): void {
    const route = this.ownRoute(token, id);
    this.data.routes = this.data.routes.filter((r) => r !== route);
    this.save();
  }

  suggest(
    token: string | null,
    body: {
      name: string;
      description?: string;
      type: PlaceType;
      latitude: number;
      longitude: number;
      language?: string;
    },
  ): Suggestion {
    const user = this.user(token);
    if (!body.name?.trim()) {
      throw new DemoError(400, 'One or more validation errors occurred.');
    }
    const province = this.api.provinceAt(body.latitude, body.longitude);
    if (!province) {
      throw new DemoError(400, 'The location must be inside Türkiye.');
    }
    const suggestion: DemoSuggestion = {
      id: this.data.nextId++,
      userId: user.id,
      name: body.name.trim(),
      description: body.description?.trim() ?? '',
      language: body.language ?? 'tr',
      type: body.type,
      latitude: body.latitude,
      longitude: body.longitude,
      provinceId: province.plateCode,
      provinceName: province.name,
      status: 'Pending',
      suggestedBy: user.displayName,
      createdAt: new Date().toISOString(),
      reviewedAt: null,
      rejectionReason: null,
      placeSlug: null,
    };
    this.data.suggestions.push(suggestion);
    this.save();
    demoEvents.next({ kind: 'suggestionCreated', userId: user.id, suggestion: strip(suggestion) });
    return strip(suggestion);
  }

  suggestions(token: string | null, mine: boolean, status: SuggestionStatus | null): Suggestion[] {
    const user = this.user(token);
    if (!mine && user.role !== 'Admin') {
      throw new DemoError(403, 'Forbidden');
    }
    return this.data.suggestions
      .filter((s) => (!mine || s.userId === user.id) && (!status || s.status === status))
      .reverse()
      .map(strip);
  }

  review(token: string | null, id: number, approve: boolean, reason?: string): Suggestion {
    if (this.user(token).role !== 'Admin') {
      throw new DemoError(403, 'Forbidden');
    }
    const suggestion = this.data.suggestions.find((s) => s.id === id);
    if (!suggestion) {
      throw new DemoError(404, `Suggestion ${id} was not found.`);
    }
    if (suggestion.status !== 'Pending') {
      throw new DemoError(400, `The suggestion was already ${suggestion.status.toLowerCase()}.`);
    }
    if (!approve && !reason?.trim()) {
      throw new DemoError(400, 'A reason is required.');
    }
    suggestion.status = approve ? 'Approved' : 'Rejected';
    suggestion.reviewedAt = new Date().toISOString();
    suggestion.rejectionReason = approve ? null : reason!.trim();
    if (approve) {
      suggestion.placeSlug = `${slugify(suggestion.name)}-${suggestion.id}`;
      this.addPlace(suggestion);
    }
    this.save();
    demoEvents.next({
      kind: 'suggestionReviewed',
      userId: suggestion.userId,
      suggestion: strip(suggestion),
    });
    return strip(suggestion);
  }

  private addPlace(s: DemoSuggestion): void {
    const text = { name: s.name, description: s.description };
    this.api.addPlace({
      slug: s.placeSlug!,
      type: s.type,
      latitude: s.latitude,
      longitude: s.longitude,
      provincePlateCode: s.provinceId,
      provinceName: s.provinceName,
      isUnescoWorldHeritage: false,
      translations: { tr: text, en: text },
    });
  }

  private details(route: DemoRoute, language: string): RouteDetails {
    let previous: PlaceSummary | null = null;
    const stops = route.slugs.map((slug, index) => {
      const place = this.placeOrThrow(slug, language);
      const km = previous ? round(distance(previous, place)) : 0;
      previous = place;
      return { position: index + 1, place, distanceFromPreviousKm: km };
    });
    const totalDistanceKm = round(stops.reduce((sum, s) => sum + s.distanceFromPreviousKm, 0));
    return { id: route.id, name: route.name, stops, totalDistanceKm, updatedAt: route.updatedAt };
  }

  private placeOrThrow(slug: string, language: string): PlaceSummary {
    const place = this.api.summary(slug, language);
    if (!place) {
      throw new DemoError(404, `Unknown place: ${slug}.`);
    }
    return place;
  }

  private ownRoute(token: string | null, id: number): DemoRoute {
    const userId = this.user(token).id;
    const route = this.data.routes.find((r) => r.id === id && r.userId === userId);
    if (!route) {
      throw new DemoError(404, `Route ${id} was not found.`);
    }
    return route;
  }

  /** Demo tokens are "demo.<user id>"; anything else is a 401, like an invalid JWT. */
  private user(token: string | null): DemoUser {
    const id = Number(/^demo\.(\d+)$/.exec(token ?? '')?.[1]);
    const user = this.data.users.find((u) => u.id === id);
    if (!user) {
      throw new DemoError(401, 'Unauthorized');
    }
    return user;
  }

  private signIn(user: DemoUser): AuthResult {
    const expiresAt = new Date(Date.now() + 24 * 60 * 60 * 1000).toISOString();
    return { accessToken: `demo.${user.id}`, expiresAt, user: this.me(`demo.${user.id}`) };
  }

  private load(): DemoData {
    try {
      const saved = JSON.parse(localStorage.getItem(storageKey) ?? 'null') as DemoData | null;
      if (saved) {
        return saved;
      }
    } catch {
      // Start fresh
    }
    return {
      nextId: 2,
      users: [
        {
          id: 1,
          email: demoAdmin.email,
          displayName: 'Admin',
          role: 'Admin',
          password: demoAdmin.password,
        },
      ],
      favorites: [],
      routes: [],
      suggestions: [],
    };
  }

  private save(): void {
    try {
      localStorage.setItem(storageKey, JSON.stringify(this.data));
    } catch {
      // Private mode: data lasts for this visit only
    }
  }
}

function strip({ userId: _, ...suggestion }: DemoSuggestion): Suggestion {
  return suggestion;
}

function distance(a: PlaceSummary, b: PlaceSummary): number {
  return haversineKm(a.latitude, a.longitude, b.latitude, b.longitude);
}

function round(km: number): number {
  return Math.round(km * 100) / 100;
}

function slugify(name: string): string {
  return fold(name)
    .replace(/[^a-z0-9]+/g, '-')
    .replace(/^-|-$/g, '');
}
