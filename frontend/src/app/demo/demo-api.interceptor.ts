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
import { DemoBackend, DemoError } from './demo-backend';
import { SuggestionStatus } from '../core/account.models';

let demo$: Observable<{ api: DemoApi; backend: DemoBackend }> | undefined;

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
  demo$ ??= forkJoin([
    http.get<DemoPlace[]>('demo/places.json'),
    http.get<ProvinceFeatureCollection>('demo/provinces.geojson'),
  ]).pipe(
    map(([places, provinces]) => {
      const api = new DemoApi(places, provinces);
      return { api, backend: new DemoBackend(api) };
    }),
    shareReplay(1),
  );

  return demo$.pipe(switchMap(({ api, backend }) => handle(api, backend, request, url)));
};

function handle(
  api: DemoApi,
  backend: DemoBackend,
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
  const endpoint = accountEndpoints
    .filter(([method]) => method === request.method)
    .map(([, pattern, handler]) => ({ match: pattern.exec(path), handler }))
    .find(({ match }) => match);
  if (endpoint) {
    try {
      const token = request.headers.get('Authorization')?.replace(/^Bearer /, '') ?? null;
      const accountRequest = {
        token,
        body: request.body as never,
        params: url.searchParams,
        language,
      };
      const body = endpoint.handler(backend, accountRequest, endpoint.match![1]) ?? null;
      return of(new HttpResponse({ status: body === null ? 204 : 200, body, url: url.href }));
    } catch (error) {
      if (error instanceof DemoError) {
        return fail(error.status, error.title);
      }
      throw error;
    }
  }
  if (path === '/api/places/geojson') return ok(api.geoJson(url.searchParams, language));
  if (path === '/api/places/nearby') return ok(api.nearby(url.searchParams, language));
  if (path === '/api/provinces/geojson') return ok(api.provinceGeoJson());

  const slug = /^\/api\/places\/([^/]+)$/.exec(path)?.[1];
  const details = slug ? api.details(decodeURIComponent(slug), language) : null;
  return details ? ok(details) : fail(404, 'Not found');
}

interface AccountRequest {
  token: string | null;
  body: never;
  params: URLSearchParams;
  language: string;
}

type AccountHandler = (backend: DemoBackend, request: AccountRequest, id: string) => unknown;

/** Account endpoints answered by the in-browser DemoBackend. A null result means "204 No Content". */
const accountEndpoints: [method: string, path: RegExp, handler: AccountHandler][] = [
  ['POST', /^\/api\/auth\/register$/, (b, r) => b.register(r.body)],
  ['POST', /^\/api\/auth\/login$/, (b, r) => b.login(r.body)],
  ['GET', /^\/api\/auth\/me$/, (b, r) => b.me(r.token)],
  ['GET', /^\/api\/me\/favorites$/, (b, r) => b.favorites(r.token, r.language)],
  [
    'PUT',
    /^\/api\/me\/favorites\/([^/]+)$/,
    (b, r, slug) => b.setFavorite(r.token, decodeURIComponent(slug), true),
  ],
  [
    'DELETE',
    /^\/api\/me\/favorites\/([^/]+)$/,
    (b, r, slug) => b.setFavorite(r.token, decodeURIComponent(slug), false),
  ],
  ['GET', /^\/api\/routes$/, (b, r) => b.routes(r.token)],
  ['POST', /^\/api\/routes$/, (b, r) => b.saveRoute(r.token, null, r.body, r.language)],
  ['GET', /^\/api\/routes\/(\d+)$/, (b, r, id) => b.route(r.token, +id, r.language)],
  ['PUT', /^\/api\/routes\/(\d+)$/, (b, r, id) => b.saveRoute(r.token, +id, r.body, r.language)],
  ['DELETE', /^\/api\/routes\/(\d+)$/, (b, r, id) => b.deleteRoute(r.token, +id)],
  [
    'POST',
    /^\/api\/routes\/(\d+)\/optimize$/,
    (b, r, id) => b.optimizeRoute(r.token, +id, r.language),
  ],
  ['POST', /^\/api\/suggestions$/, (b, r) => b.suggest(r.token, r.body)],
  ['GET', /^\/api\/suggestions\/mine$/, (b, r) => b.suggestions(r.token, true, null)],
  [
    'GET',
    /^\/api\/admin\/suggestions$/,
    (b, r) => b.suggestions(r.token, false, r.params.get('status') as SuggestionStatus | null),
  ],
  [
    'POST',
    /^\/api\/admin\/suggestions\/(\d+)\/approve$/,
    (b, r, id) => b.review(r.token, +id, true),
  ],
  [
    'POST',
    /^\/api\/admin\/suggestions\/(\d+)\/reject$/,
    (b, r, id) => b.review(r.token, +id, false, (r.body as { reason?: string }).reason),
  ],
];
