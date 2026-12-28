import {
  HttpErrorResponse,
  HttpInterceptorFn,
  HttpRequest,
  HttpResponse,
} from '@angular/common/http';
import { Observable, forkJoin, from, map, of, shareReplay, switchMap, throwError } from 'rxjs';
import { inject } from '@angular/core';
import { HttpBackend, HttpClient } from '@angular/common/http';
import { ProvinceFeatureCollection } from '../core/places.models';
import { DemoApi, DemoPlace, previewFile } from './demo-api';

let api$: Observable<DemoApi> | undefined;

/**
 * Used only in the GitHub Pages build (environment.demo). Instead of sending /api requests to the
 * ASP.NET Core backend, it answers them in the browser from static files in public/demo.
 * Like a mock server, but shipped with the app, so the demo needs no hosting for an API or database.
 */
export const demoApiInterceptor: HttpInterceptorFn = (request, next) => {
  const url = new URL(request.urlWithParams, location.origin);
  if (!url.pathname.startsWith('/api/')) {
    return next(request);
  }

  // HttpBackend skips the interceptors, so loading the demo files does not loop back here
  const http = new HttpClient(inject(HttpBackend));
  api$ ??= forkJoin([
    http.get<DemoPlace[]>('demo/places.json'),
    http.get<ProvinceFeatureCollection>('demo/provinces.geojson'),
  ]).pipe(
    map(([places, provinces]) => new DemoApi(places, provinces)),
    shareReplay(1),
  );

  return api$.pipe(switchMap((api) => handle(api, request, url)));
};

function handle(
  api: DemoApi,
  request: HttpRequest<unknown>,
  url: URL,
): Observable<HttpResponse<unknown>> {
  const language =
    request.headers.get('Accept-Language') ?? url.searchParams.get('culture') ?? 'tr';
  const path = url.pathname;
  const ok = (body: unknown) => of(new HttpResponse({ status: 200, body, url: url.href }));
  const fail = (status: number, title: string, detail?: string) =>
    throwError(() => new HttpErrorResponse({ status, url: url.href, error: { title, detail } }));

  if (request.method === 'POST' && path === '/api/import/preview') {
    const file = (request.body as FormData).get('file') as File;
    return from(file.text()).pipe(
      switchMap((content) => {
        try {
          return ok(previewFile(file.name, content));
        } catch (error) {
          return fail(400, 'The file could not be read.', (error as Error).message);
        }
      }),
    );
  }
  if (path === '/api/places/geojson') return ok(api.geoJson(url.searchParams, language));
  if (path === '/api/places/nearby') return ok(api.nearby(url.searchParams, language));
  if (path === '/api/provinces/geojson') return ok(api.provinceGeoJson());

  const slug = /^\/api\/places\/([^/]+)$/.exec(path)?.[1];
  const details = slug ? api.details(decodeURIComponent(slug), language) : null;
  return details ? ok(details) : fail(404, 'Not found');
}
