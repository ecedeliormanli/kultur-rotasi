import { DemoApi, DemoPlace, fold, haversineKm, previewFile } from './demo-api';
import { ProvinceFeatureCollection } from '../core/places.models';

const place = (
  slug: string,
  latitude: number,
  longitude: number,
  extra: Partial<DemoPlace> = {},
): DemoPlace => ({
  slug,
  type: 'Museum',
  latitude,
  longitude,
  provincePlateCode: 6,
  provinceName: 'Ankara',
  isUnescoWorldHeritage: false,
  translations: {
    tr: { name: `${slug} tr`, description: '' },
    en: { name: `${slug} en`, description: '' },
  },
  ...extra,
});

const provinces: ProvinceFeatureCollection = {
  type: 'FeatureCollection',
  features: [6, 7].map((plateCode) => ({
    type: 'Feature',
    geometry: { type: 'Polygon', coordinates: [] },
    properties: { plateCode, name: String(plateCode), placeCount: 0 },
  })),
};

describe('DemoApi', () => {
  const api = new DemoApi(
    [
      place('anitkabir', 39.925, 32.8369, { type: 'Monument' }),
      place('museum', 39.9385, 32.8617),
      place('aspendos', 36.939, 31.172, { provincePlateCode: 7, isUnescoWorldHeritage: true }),
    ],
    provinces,
  );

  it('filters like the API and returns names in the requested language', () => {
    const result = api.geoJson(new URLSearchParams({ type: 'Museum' }), 'en');
    expect(result.features.map((f) => f.properties.name)).toEqual(['museum en', 'aspendos en']);
    expect(api.geoJson(new URLSearchParams({ unesco: 'true' }), 'tr').features).toHaveLength(1);
    expect(api.geoJson(new URLSearchParams({ search: 'ANIT' }), 'tr').features).toHaveLength(1);
  });

  it('finds nearby places sorted by distance', () => {
    const result = api.nearby(
      new URLSearchParams({ latitude: '39.93', longitude: '32.85', radiusKm: '10' }),
      'tr',
    );
    expect(result.map((p) => p.slug)).toEqual(['anitkabir', 'museum']);
  });

  it('counts places per province', () => {
    const counts = api.provinceGeoJson().features.map((f) => f.properties.placeCount);
    expect(counts).toEqual([2, 1]);
  });

  it('searches without case or Turkish accents', () => {
    expect(fold('Anıtkabir')).toBe(fold('ANITKABİR'));
    expect(fold('Çatalhöyük')).toBe('catalhoyuk');
  });

  it('returns null for an unknown slug', () => {
    expect(api.details('nope', 'tr')).toBeNull();
  });
});

describe('demo helpers', () => {
  it('measures great-circle distance in km', () => {
    // Ankara → İstanbul, about 350 km in a straight line
    expect(haversineKm(39.93, 32.85, 41.01, 28.98)).toBeCloseTo(350, -1);
  });

  it('reads KML placemarks', () => {
    const kml = `<kml xmlns="http://www.opengis.net/kml/2.2"><Document>
      <Placemark><name>A</name><Point><coordinates>30.1,36.5,0</coordinates></Point></Placemark>
      <Placemark><name>B</name><LineString><coordinates>30,36 31,37</coordinates></LineString></Placemark>
    </Document></kml>`;
    const result = previewFile('route.kml', kml);
    expect(result.features.map((f) => f.geometry.type)).toEqual(['Point', 'LineString']);
    expect(result.features[0].properties?.['name']).toBe('A');
  });

  it('rejects other file types', () => {
    expect(() => previewFile('notes.txt', '')).toThrow();
  });
});
