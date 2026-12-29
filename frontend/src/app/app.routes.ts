import { Routes } from '@angular/router';
import { adminGuard, signedInGuard } from './core/auth.guards';

// Every page is lazy loaded: Leaflet and each screen download only when opened
export const routes: Routes = [
  { path: '', loadComponent: () => import('./features/map/map-page').then((m) => m.MapPage) },
  {
    path: 'login',
    loadComponent: () => import('./features/auth/login-page').then((m) => m.LoginPage),
  },
  {
    path: 'favorites',
    canActivate: [signedInGuard],
    loadComponent: () =>
      import('./features/favorites/favorites-page').then((m) => m.FavoritesPage),
  },
  {
    path: 'routes',
    canActivate: [signedInGuard],
    loadComponent: () => import('./features/routes/routes-page').then((m) => m.RoutesPage),
  },
  {
    path: 'suggest',
    canActivate: [signedInGuard],
    loadComponent: () => import('./features/suggest/suggest-page').then((m) => m.SuggestPage),
  },
  {
    path: 'admin',
    canActivate: [signedInGuard, adminGuard],
    loadComponent: () => import('./features/admin/admin-page').then((m) => m.AdminPage),
  },
  { path: '**', redirectTo: '' },
];
