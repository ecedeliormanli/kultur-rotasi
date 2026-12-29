import type { Feature, FeatureCollection, Geometry, Position } from 'geojson';
import { PlaceSummary } from '../core/account.models';
import {
  NearbyPlace,
  PlaceDetails,
  PlaceFeatureCollection,
  PlaceType,
  ProvinceFeatureCollection,
} from '../core/places.models';

/** One place as stored in public/demo/places.json (the backend seed file plus the province name). */
export interface DemoPlace {
  slug: string;
  type: PlaceType;
  latitude: number;
  longitude: number;
  provincePlateCode: number;
  provinceName: string;
  isUnescoWorldHeritage: boolean;
  translations: Record<string, { name: string; description: string }>;
}

/**
 * A small in-browser copy of the API's read endpoints, used only by the GitHub Pages demo.
 * The real logic (spatial SQL on SQL Server) lives in the backend; this mirrors its responses.
 */
export class DemoApi {
  constructor(
    private readonly places: DemoPlace[],
    private readonly provinces: ProvinceFeatureCollection,
  ) {}

  geoJson(params: URLSearchParams, language: string): PlaceFeatureCollection {
    const type = params.get('type');
    const unesco = params.get('unesco') === 'true';
    const search = fold(params.get('search')?.trim() ?? '');

    const features = this.places
      .filter((p) => !type || p.type === type)
      .filter((p) => !unesco || p.isUnescoWorldHeritage)
      .filter(
        (p) => !search || Object.values(p.translations).some((t) => fold(t.name).includes(search)),
      )
      .map((p) => ({
        type: 'Feature' as const,
        geometry: {
          type: 'Point' as const,
          coordinates: [p.longitude, p.latitude] as [number, number],
        },
        properties: {
          id: this.idOf(p),
          slug: p.slug,
          name: this.text(p, language).name,
          type: p.type,
          provinceName: p.provinceName,
          isUnescoWorldHeritage: p.isUnescoWorldHeritage,
        },
      }));
    return { type: 'FeatureCollection', features };
  }

  details(slug: string, language: string): PlaceDetails | null {
    const place = this.places.find((p) => p.slug === slug);
    if (!place) {
      return null;
    }
    const text = this.text(place, language);
    return {
      id: this.idOf(place),
      slug: place.slug,
      language,
      name: text.name,
      description: text.description,
      type: place.type,
      latitude: place.latitude,
      longitude: place.longitude,
      provinceId: place.provincePlateCode,
      provinceName: place.provinceName,
      isUnescoWorldHeritage: place.isUnescoWorldHeritage,
    };
  }

  /** Great-circle distance, like SQL Server geography STDistance (which the real API uses). */
  nearby(params: URLSearchParams, language: string): NearbyPlace[] {
    const latitude = Number(params.get('latitude'));
    const longitude = Number(params.get('longitude'));
    const radiusKm = Number(params.get('radiusKm') ?? 10);
    const limit = Number(params.get('limit') ?? 20);

    return this.places
      .map((p) => ({
        place: p,
        distanceKm: haversineKm(latitude, longitude, p.latitude, p.longitude),
      }))
      .filter((x) => x.distanceKm <= radiusKm)
      .sort((a, b) => a.distanceKm - b.distanceKm)
      .slice(0, limit)
      .map(({ place, distanceKm }) => ({
        id: this.idOf(place),
        slug: place.slug,
        name: this.text(place, language).name,
        type: place.type,
        latitude: place.latitude,
        longitude: place.longitude,
        provinceName: place.provinceName,
        isUnescoWorldHeritage: place.isUnescoWorldHeritage,
        distanceKm: Math.round(distanceKm * 100) / 100,
      }));
  }

  provinceGeoJson(): ProvinceFeatureCollection {
    const counts = new Map<number, number>();
    for (const p of this.places) {
      counts.set(p.provincePlateCode, (counts.get(p.provincePlateCode) ?? 0) + 1);
    }
    return {
      type: 'FeatureCollection',
      features: this.provinces.features.map((f) => ({
        ...f,
        properties: { ...f.properties, placeCount: counts.get(f.properties.plateCode) ?? 0 },
      })),
    };
  }

  /** A place as it appears in favourites and route stops. */
  summary(slug: string, language: string): PlaceSummary | null {
    const place = this.places.find((p) => p.slug === slug);
    return place
      ? {
          id: this.idOf(place),
          slug: place.slug,
          name: this.text(place, language).name,
          type: place.type,
          latitude: place.latitude,
          longitude: place.longitude,
          provinceId: place.provincePlateCode,
          provinceName: place.provinceName,
          isUnescoWorldHeritage: place.isUnescoWorldHeritage,
        }
      : null;
  }

  /** Adds an approved suggestion to the map. */
  addPlace(place: DemoPlace): void {
    if (!this.places.some((p) => p.slug === place.slug)) {
      this.places.push(place);
    }
  }

  /** Point-in-polygon (ray casting), like the API's SQL Server geography STContains. */
  provinceAt(latitude: number, longitude: number): { plateCode: number; name: string } | null {
    const inside = (ring: Position[]) => {
      let result = false;
      for (let i = 0, j = ring.length - 1; i < ring.length; j = i++) {
        const [xi, yi] = ring[i];
        const [xj, yj] = ring[j];
        if (
          yi > latitude !== yj > latitude &&
          longitude < ((xj - xi) * (latitude - yi)) / (yj - yi) + xi
        ) {
          result = !result;
        }
      }
      return result;
    };
    const feature = this.provinces.features.find(({ geometry }) => {
      const polygons = geometry.type === 'Polygon' ? [geometry.coordinates] : geometry.coordinates;
      return polygons.some(([outer, ...holes]) => inside(outer) && !holes.some(inside));
    });
    return feature
      ? { plateCode: feature.properties.plateCode, name: feature.properties.name }
      : null;
  }

  private text(place: DemoPlace, language: string) {
    return place.translations[language] ?? place.translations['tr'];
  }

  /** Ids follow the seed order, like the database identity column. */
  private idOf(place: DemoPlace): number {
    return this.places.indexOf(place) + 1;
  }
}

/** Case- and accent-insensitive text, like the database collation: "anit" finds "Anıtkabir". */
export function fold(text: string): string {
  return text
    .toLocaleLowerCase('tr')
    .replace(/ı/g, 'i')
    .normalize('NFD')
    .replace(/[\u0300-\u036f]/g, '');
}

export function haversineKm(lat1: number, lon1: number, lat2: number, lon2: number): number {
  const toRad = (d: number) => (d * Math.PI) / 180;
  const a =
    Math.sin(toRad(lat2 - lat1) / 2) ** 2 +
    Math.cos(toRad(lat1)) * Math.cos(toRad(lat2)) * Math.sin(toRad(lon2 - lon1) / 2) ** 2;
  return 2 * 6371.0088 * Math.asin(Math.sqrt(a));
}

/**
 * File preview without the server: GeoJSON is read as is; KML Placemarks with Point, LineString
 * or Polygon are converted. DOMParser does not load external entities, so there is no XXE risk.
 */
export function previewFile(fileName: string, content: string): FeatureCollection {
  if (/\.(geo)?json$/i.test(fileName)) {
    const data = JSON.parse(content);
    if (data?.type === 'FeatureCollection') return data;
    if (data?.type === 'Feature') return { type: 'FeatureCollection', features: [data] };
    return {
      type: 'FeatureCollection',
      features: [{ type: 'Feature', geometry: data, properties: {} }],
    };
  }
  if (!/\.kml$/i.test(fileName)) {
    throw new Error('Only .kml, .geojson and .json files are supported.');
  }

  const doc = new DOMParser().parseFromString(content, 'application/xml');
  if (doc.querySelector('parsererror')) {
    throw new Error('The KML file is not valid XML.');
  }
  const coords = (el: Element | null): Position[] =>
    (el?.textContent ?? '')
      .trim()
      .split(/\s+/)
      .filter(Boolean)
      .map((c) => c.split(',').slice(0, 2).map(Number));

  const features: Feature[] = [];
  for (const placemark of Array.from(doc.getElementsByTagName('Placemark'))) {
    const name = placemark.getElementsByTagName('name')[0]?.textContent ?? '';
    const point = placemark.getElementsByTagName('Point')[0];
    const line = placemark.getElementsByTagName('LineString')[0];
    const polygon = placemark.getElementsByTagName('Polygon')[0];
    let geometry: Geometry | null = null;
    if (point) {
      geometry = {
        type: 'Point',
        coordinates: coords(point.getElementsByTagName('coordinates')[0])[0],
      };
    } else if (line) {
      geometry = {
        type: 'LineString',
        coordinates: coords(line.getElementsByTagName('coordinates')[0]),
      };
    } else if (polygon) {
      const rings = Array.from(polygon.getElementsByTagName('LinearRing')).map((r) =>
        coords(r.getElementsByTagName('coordinates')[0]),
      );
      geometry = { type: 'Polygon', coordinates: rings };
    }
    if (geometry) {
      features.push({ type: 'Feature', geometry, properties: { name } });
    }
  }
  if (features.length === 0) {
    throw new Error('No Point, LineString or Polygon placemarks found.');
  }
  return { type: 'FeatureCollection', features };
}
