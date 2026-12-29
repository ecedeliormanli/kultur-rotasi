import {
  Component,
  DestroyRef,
  ElementRef,
  afterNextRender,
  effect,
  inject,
  input,
  output,
  viewChild,
} from '@angular/core';
import L, { baseLayer, textContent } from '../features/map/leaflet';
import { GeoPoint } from '../core/places.models';

export interface MapStop extends GeoPoint {
  name: string;
}

/**
 * A small Leaflet map for the routes and suggestion pages: draws numbered stops joined by a line,
 * or a single pin, and reports clicks. The full map page uses PlaceMap instead.
 */
@Component({
  selector: 'app-mini-map',
  template: `<div #map></div>`,
  styles: `
    :host,
    div {
      display: block;
      height: 100%;
      min-height: 320px;
    }
  `,
})
export class MiniMap {
  readonly stops = input<MapStop[]>([]);
  readonly pin = input<GeoPoint | null>(null);
  readonly mapClick = output<GeoPoint>();

  private readonly container = viewChild.required<ElementRef<HTMLElement>>('map');
  private readonly layer = L.layerGroup();
  private map?: L.Map;

  constructor() {
    afterNextRender(() => {
      this.map = L.map(this.container().nativeElement).setView([39, 35.2], 6);
      baseLayer().addTo(this.map);
      this.layer.addTo(this.map);
      this.map.on('click', (e: L.LeafletMouseEvent) =>
        this.mapClick.emit({ latitude: e.latlng.lat, longitude: e.latlng.lng }),
      );
      this.draw();
    });
    inject(DestroyRef).onDestroy(() => this.map?.remove());
    effect(() => this.draw());
  }

  private draw(): void {
    const stops = this.stops();
    const pin = this.pin();
    if (!this.map) {
      return;
    }

    this.layer.clearLayers();
    const points = stops.map((s): L.LatLngTuple => [s.latitude, s.longitude]);
    if (points.length > 1) {
      L.polyline(points, { color: '#c2410c', weight: 4, opacity: 0.85, dashArray: '8 6' }).addTo(
        this.layer,
      );
    }
    stops.forEach((stop, index) =>
      L.marker(points[index], {
        icon: L.divIcon({ className: '', html: `<span class="stop-marker">${index + 1}</span>` }),
      })
        .bindTooltip(textContent(stop.name))
        .addTo(this.layer),
    );
    if (pin) {
      L.circleMarker([pin.latitude, pin.longitude], {
        radius: 9,
        color: '#fff',
        weight: 3,
        fillColor: '#0f766e',
        fillOpacity: 1,
      }).addTo(this.layer);
    }

    if (points.length) {
      // No animation: a zoom still running when the page closes makes Leaflet throw
      this.map.fitBounds(L.latLngBounds(points), {
        padding: [40, 40],
        maxZoom: 10,
        animate: false,
      });
    }
  }
}
