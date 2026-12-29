import { PlaceType } from './places.models';

/** Shapes of the account endpoints (see KulturRotasi.Application Auth, Suggestions, Routes). */

export type UserRole = 'User' | 'Admin';

export interface User {
  id: number;
  email: string;
  displayName: string;
  role: UserRole;
}

export interface AuthResult {
  accessToken: string;
  expiresAt: string;
  user: User;
}

export type SuggestionStatus = 'Pending' | 'Approved' | 'Rejected';

export interface Suggestion {
  id: number;
  name: string;
  description: string;
  language: string;
  type: PlaceType;
  latitude: number;
  longitude: number;
  provinceId: number;
  provinceName: string;
  status: SuggestionStatus;
  suggestedBy: string;
  createdAt: string;
  reviewedAt: string | null;
  rejectionReason: string | null;
  placeSlug: string | null;
}

export interface NewSuggestion {
  name: string;
  description: string;
  type: PlaceType;
  latitude: number;
  longitude: number;
  language: string;
}

/** A place as it appears in lists (favourites, route stops). */
export interface PlaceSummary {
  id: number;
  slug: string;
  name: string;
  type: PlaceType;
  latitude: number;
  longitude: number;
  provinceId: number;
  provinceName: string;
  isUnescoWorldHeritage: boolean;
}

export interface RouteSummary {
  id: number;
  name: string;
  stopCount: number;
  totalDistanceKm: number;
  updatedAt: string;
}

export interface RouteStop {
  position: number;
  place: PlaceSummary;
  distanceFromPreviousKm: number;
}

export interface RouteDetails {
  id: number;
  name: string;
  stops: RouteStop[];
  totalDistanceKm: number;
  updatedAt: string;
}

export interface RouteRequest {
  name: string;
  placeSlugs: string[];
}

/** Limits enforced by the API (TravelRoute.MinStops / MaxStops). */
export const routeLimits = { minStops: 2, maxStops: 25 } as const;
