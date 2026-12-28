// Builds the static data for the browser-only demo (GitHub Pages) from the backend seed files,
// so the demo shows exactly the same places and provinces as the real API.
// Usage: node scripts/build-demo-data.mjs  → public/demo/{places.json,provinces.geojson}
import { mkdirSync, readFileSync, writeFileSync } from 'node:fs';
import { dirname, join } from 'node:path';
import { fileURLToPath } from 'node:url';

const root = join(dirname(fileURLToPath(import.meta.url)), '..');
const seed = join(root, '../backend/src/KulturRotasi.Infrastructure/Persistence/Seed');
const out = join(root, 'public/demo');
mkdirSync(out, { recursive: true });

const { places } = JSON.parse(readFileSync(join(seed, 'places.json'), 'utf8'));
const provinces = JSON.parse(readFileSync(join(seed, 'provinces.geojson'), 'utf8'));
const names = new Map(provinces.features.map((f) => [f.properties.plateCode, f.properties.name]));

writeFileSync(
  join(out, 'places.json'),
  JSON.stringify(places.map((p) => ({ ...p, provinceName: names.get(p.provincePlateCode) }))),
);

// Rounds to ~100 m and drops repeated points: the file shrinks a lot and the map looks the same
const round = (n) => Math.round(n * 1000) / 1000;
const simplifyRing = (ring) => {
  const result = [];
  for (const [x, y] of ring) {
    const point = [round(x), round(y)];
    const last = result.at(-1);
    if (!last || last[0] !== point[0] || last[1] !== point[1]) result.push(point);
  }
  return result;
};
const simplify = (g) =>
  g.type === 'Polygon'
    ? { type: g.type, coordinates: g.coordinates.map(simplifyRing) }
    : { type: g.type, coordinates: g.coordinates.map((p) => p.map(simplifyRing)) };

writeFileSync(
  join(out, 'provinces.geojson'),
  JSON.stringify({
    type: 'FeatureCollection',
    attribution: provinces.attribution,
    features: provinces.features.map((f) => ({
      type: 'Feature',
      properties: f.properties,
      geometry: simplify(f.geometry),
    })),
  }),
);
console.log(
  `demo data: ${places.length} places, ${provinces.features.length} provinces → public/demo`,
);
