// Import order matters: Leaflet, then the global it needs, then the plugin that extends it
import L from 'leaflet';
import './leaflet-global';
import 'leaflet.heat';

export default L;

/** Light, muted base map (CARTO Voyager on OpenStreetMap data), so coloured markers stand out. */
export function baseLayer(): L.TileLayer {
  return L.tileLayer('https://{s}.basemaps.cartocdn.com/rastertiles/voyager/{z}/{x}/{y}{r}.png', {
    maxZoom: 19,
    attribution:
      '&copy; <a href="https://www.openstreetmap.org/copyright">OpenStreetMap</a> contributors &copy; <a href="https://carto.com/attributions">CARTO</a>',
  });
}

/**
 * Tooltip content as plain text. Leaflet treats a string as HTML, and place names can come from
 * user suggestions, so they are never passed as a string (no stored XSS).
 */
export function textContent(text: string): HTMLElement {
  const element = document.createElement('span');
  element.textContent = text;
  return element;
}
