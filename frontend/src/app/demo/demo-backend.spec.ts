import { DemoApi, DemoPlace } from './demo-api';
import { DemoBackend, DemoError } from './demo-backend';
import { demoAdmin, demoEvents } from './demo-events';
import { ProvinceFeatureCollection } from '../core/places.models';

const place = (slug: string, latitude: number, longitude: number): DemoPlace => ({
  slug,
  type: 'ArchaeologicalSite',
  latitude,
  longitude,
  provincePlateCode: 35,
  provinceName: 'İzmir',
  isUnescoWorldHeritage: false,
  translations: { tr: { name: slug, description: '' } },
});

// One square "province" around 37–39 N, 26–28 E
const provinces: ProvinceFeatureCollection = {
  type: 'FeatureCollection',
  features: [
    {
      type: 'Feature',
      geometry: {
        type: 'Polygon',
        coordinates: [
          [
            [26, 37],
            [28, 37],
            [28, 39],
            [26, 39],
            [26, 37],
          ],
        ],
      },
      properties: { plateCode: 35, name: 'İzmir', placeCount: 0 },
    },
  ],
};

function status(action: () => unknown): number {
  try {
    action();
    return 200;
  } catch (error) {
    return (error as DemoError).status;
  }
}

describe('DemoBackend', () => {
  let backend: DemoBackend;
  let api: DemoApi;

  beforeEach(() => {
    localStorage.clear();
    api = new DemoApi([place('a', 38, 26.5), place('b', 38, 27.9), place('c', 38, 27)], provinces);
    backend = new DemoBackend(api);
  });

  it('registers, signs in and rejects a wrong password with 401', () => {
    const { accessToken, user } = backend.register({
      displayName: 'Ece',
      email: 'Ece@Test.local',
      password: 'Passw0rd!',
    });

    expect(user.email).toBe('ece@test.local');
    expect(backend.me(accessToken).role).toBe('User');
    expect(status(() => backend.login({ email: 'ece@test.local', password: 'wrong' }))).toBe(401);
    expect(
      status(() =>
        backend.register({ displayName: 'X', email: 'ece@test.local', password: 'Passw0rd!' }),
      ),
    ).toBe(409);
  });

  it('keeps favourites per user', () => {
    const one = backend.register({
      displayName: 'A',
      email: 'a@t.l',
      password: 'Passw0rd!',
    }).accessToken;
    const two = backend.register({
      displayName: 'B',
      email: 'b@t.l',
      password: 'Passw0rd!',
    }).accessToken;

    backend.setFavorite(one, 'a', true);

    expect(backend.favorites(one, 'tr').map((p) => p.slug)).toEqual(['a']);
    expect(backend.favorites(two, 'tr')).toEqual([]);
    expect(status(() => backend.setFavorite(one, 'nowhere', true))).toBe(404);
  });

  it('optimises a route with nearest neighbour and hides it from other users', () => {
    const token = backend.register({
      displayName: 'A',
      email: 'a@t.l',
      password: 'Passw0rd!',
    }).accessToken;
    const other = backend.register({
      displayName: 'B',
      email: 'b@t.l',
      password: 'Passw0rd!',
    }).accessToken;

    const route = backend.saveRoute(
      token,
      null,
      { name: 'Ege', placeSlugs: ['a', 'b', 'c'] },
      'tr',
    );
    const optimized = backend.optimizeRoute(token, route.id, 'tr');

    expect(optimized.stops.map((s) => s.place.slug)).toEqual(['a', 'c', 'b']);
    expect(optimized.totalDistanceKm).toBeLessThan(route.totalDistanceKm);
    expect(status(() => backend.route(other, route.id, 'tr'))).toBe(404);
    expect(
      status(() => backend.saveRoute(token, null, { name: 'X', placeSlugs: ['a'] }, 'tr')),
    ).toBe(400);
  });

  it('turns an approved suggestion into a place and notifies the author', () => {
    const token = backend.register({
      displayName: 'A',
      email: 'a@t.l',
      password: 'Passw0rd!',
    }).accessToken;
    const admin = backend.login(demoAdmin).accessToken;
    const events: string[] = [];
    const subscription = demoEvents.subscribe((e) =>
      events.push(`${e.kind}:${e.suggestion.status}`),
    );

    const suggestion = backend.suggest(token, {
      name: 'Yeni Müze',
      type: 'Museum',
      latitude: 38.5,
      longitude: 27.5,
    });
    expect(suggestion.provinceName).toBe('İzmir');
    expect(status(() => backend.suggestions(token, false, null))).toBe(403);

    const approved = backend.review(admin, suggestion.id, true);
    subscription.unsubscribe();

    expect(approved.placeSlug).toBe(`yeni-muze-${suggestion.id}`);
    expect(api.summary(approved.placeSlug!, 'tr')?.name).toBe('Yeni Müze');
    expect(events).toEqual(['suggestionCreated:Pending', 'suggestionReviewed:Approved']);
    expect(
      status(() =>
        backend.suggest(token, {
          name: 'Athens',
          type: 'Museum',
          latitude: 37.97,
          longitude: 23.72,
        }),
      ),
    ).toBe(400);
  });
});
