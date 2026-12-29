# Kültür Rotası

> Cultural route planner for Türkiye. Discover museums and archaeological sites on a map, run spatial queries on them, and plan your own cultural route.

[![CI](https://github.com/ecedeliormanli/kultur-rotasi/actions/workflows/ci.yml/badge.svg)](https://github.com/ecedeliormanli/kultur-rotasi/actions/workflows/ci.yml)
![License](https://img.shields.io/badge/license-MIT-green)

> **Status:** in development. This is a personal portfolio project built to learn ASP.NET Core and GIS (spatial data, OGC services).
> The focus is the backend and the spatial queries; the Angular UI is kept simple and is there to show them.
> It is not affiliated with the Republic of Türkiye Ministry of Culture and Tourism or any public institution.

**Live demo:** [ecedeliormanli.github.io/kultur-rotasi](https://ecedeliormanli.github.io/kultur-rotasi/). It is a static, browser-only build of the frontend: the same seed data is answered in the browser, with no live API, database or GeoServer behind it. Accounts, favourites, routes and suggestions work there too, but are stored only in the visitor's browser (demo admin: `admin@demo.kultur-rotasi` / `demo1234`). To see the full stack, run it locally (below).

![Map of Türkiye with places coloured by type and provinces shaded by the number of places](docs/images/map.png)

## Features

- Interactive map (Leaflet) of museums, archaeological sites, monuments and palaces
- Filters (type, UNESCO World Heritage) and name search
- Nearest places around a clicked point, within a chosen radius
- Buffer search: places inside a GeoJSON geometry or within X km of it
- Point-in-polygon: places inside a province border
- Thematic (choropleth) map of places per province and a heatmap
- GeoJSON and KML export; preview of an uploaded GeoJSON or KML file on the map (nothing is saved)
- WMS and WFS layers served by GeoServer, when run locally with Docker (`gis` profile)
- Turkish and English UI and content
- Registration and sign-in with JWT, `User` and `Admin` roles, rate-limited sign-in
- "Suggest a place" by clicking the map, with admin approval or rejection; the province is found from the point (point-in-polygon)
- Favourite places and a route planner: ordered stops drawn on the map, leg distances, route optimisation (nearest neighbour); routes also as GeoJSON from the API
- Live notifications with SignalR (new suggestion for admins, decision for the author)
- Redis-backed cache (HybridCache) for province statistics and borders
- Structured logging with Serilog, liveness and readiness health checks

## Not implemented yet

- Deployment of the full stack (API and database); only the static demo above is online

## Tech stack

| Layer | Technology |
| --- | --- |
| Backend | ASP.NET Core 10 Web API, C#, JWT bearer auth, SignalR, Serilog |
| Data | SQL Server 2025 (spatial `geography`), EF Core 10, NetTopologySuite, Redis (HybridCache) |
| GIS | GeoServer (WMS / WFS), Leaflet, GeoJSON, KML |
| Testing | xUnit, WebApplicationFactory, Testcontainers |
| Frontend | Angular 22 (standalone components, signals, httpResource), Leaflet, Transloco, SignalR client |
| DevOps | Docker Compose, GitHub Actions |

## Architecture

The backend follows a lightweight Clean Architecture. Dependencies point inwards and are enforced by unit tests (`LayerDependencyTests`).

```
Api  ──►  Application  ──►  Domain
              ▲
Infrastructure ┘
```

| Project | Responsibility |
| --- | --- |
| `KulturRotasi.Domain` | Entities and domain rules. No dependencies on other layers. |
| `KulturRotasi.Application` | Use cases (commands and queries), DTOs, validation, interfaces. |
| `KulturRotasi.Infrastructure` | EF Core, migrations, seed data, password hashing, Redis cache. |
| `KulturRotasi.Api` | Controllers, JWT setup, SignalR hub, middleware, logging, OpenAPI. |

Use cases are plain classes behind `IQueryHandler` and `ICommandHandler` (CQRS without MediatR). A decorator runs FluentValidation before every handler.

## API

Interactive documentation is at `/swagger` when the API runs in Development. Sample requests for Rider and VS Code are in [`KulturRotasi.Api.http`](backend/src/KulturRotasi.Api/KulturRotasi.Api.http).
Texts are returned in the language from `Accept-Language` or `?culture=` (`tr` or `en`, default `tr`). Errors use RFC 9457 problem details.

| Method | Endpoint | Description |
| --- | --- | --- |
| `GET` | `/api/places?type=&provinceId=&unesco=&search=&page=&pageSize=` | Filter, search and page places |
| `GET` | `/api/places/{slug}` | One place with its description |
| `GET` | `/api/places/nearby?latitude=&longitude=&radiusKm=&limit=` | Nearest places, optionally within a radius |
| `POST` | `/api/places/within` | Places inside a GeoJSON geometry or within a buffer around it |
| `GET` | `/api/places/geojson` | Places as a GeoJSON FeatureCollection |
| `GET` | `/api/places/kml` | Places as a KML file (Google Earth) |
| `GET` | `/api/provinces` | Provinces with the number of places inside each border |
| `GET` | `/api/provinces/{plateCode}/places` | Places inside a province border (point-in-polygon) |
| `GET` | `/api/provinces/geojson?toleranceDegrees=` | Simplified province borders as GeoJSON |
| `POST` | `/api/import/preview` | Converts an uploaded GeoJSON or KML file to GeoJSON for the map (nothing is saved) |

Accounts and personal data (send `Authorization: Bearer <token>`; Swagger UI has an **Authorize** button):

| Method | Endpoint | Description |
| --- | --- | --- |
| `POST` | `/api/auth/register`, `/api/auth/login` | Create an account or sign in; returns a JWT |
| `GET` | `/api/auth/me` | The signed-in user |
| `POST` | `/api/suggestions` | Suggest a place (waits for admin approval) |
| `GET` | `/api/suggestions/mine` | Own suggestions and their status |
| `GET` | `/api/admin/suggestions?status=` | Admin: all suggestions |
| `POST` | `/api/admin/suggestions/{id}/approve`, `/reject` | Admin: approve (creates the place) or reject with a reason |
| `GET` `PUT` `DELETE` | `/api/me/favorites`, `/api/me/favorites/{slug}` | Favourite places |
| `GET` `POST` | `/api/routes` | Own routes; create a route from place slugs |
| `GET` `PUT` `DELETE` | `/api/routes/{id}` | One route with leg distances |
| `POST` | `/api/routes/{id}/optimize` | Reorder stops to shorten the route |
| `GET` | `/api/routes/{id}/geojson` | Route as a LineString plus stop points |
| WebSocket | `/hubs/notifications` | SignalR: `suggestionCreated` (admins), `suggestionReviewed` (author) |
| `GET` | `/health/live`, `/health/ready` | Liveness, and readiness of SQL Server and Redis (JSON) |

In Development an admin account is created from `appsettings.Development.json` (`Auth:SeedAdmin`). New registrations always get the `User` role.

All spatial work (distance, buffer, point-in-polygon) runs inside SQL Server on `geography` columns with spatial indexes.

## Getting started

### Prerequisites

- [.NET 10 SDK](https://dotnet.microsoft.com/download)
- Node.js 24 (see `frontend/.nvmrc`)
- Docker

### Run locally

```bash
git clone https://github.com/ecedeliormanli/kultur-rotasi.git
cd kultur-rotasi

# 1. Database and cache (SQL Server and Redis in Docker)
cp .env.example .env          # if you change the password, also change it in appsettings.Development.json
docker compose up -d

# 2. API  → http://localhost:5140/swagger
#    In Development the API applies migrations and seeds 81 provinces and 40 places on startup.
cd backend
dotnet run --project src/KulturRotasi.Api

# 3. Frontend  → http://localhost:4200
#    The dev server forwards /api requests to the API (proxy.conf.json), so no CORS setup is needed.
cd ../frontend
npm install
npm start
```

### Optional: GeoServer (WMS / WFS)

GeoServer publishes the same database as OGC web services. It needs about 1 GB of RAM, so it only starts with the `gis` profile.

```bash
docker compose --profile gis up -d     # SQL Server + GeoServer → http://localhost:8080/geoserver
# run the API once (step 2) so migrations create the map views, then:
./geoserver/setup.sh                   # workspace, data store, styles and layers through the REST API
```

In the Angular app, switch on the **GeoServer WMS** layer and click the map (GetFeatureInfo).
Sample WMS / WFS requests and an explanation of the standards: [docs/geoserver.md](docs/geoserver.md).

### Tests

```bash
cd backend && dotnet test      # integration tests start their own SQL Server and Redis with Testcontainers (Docker required)
cd frontend && npm run test:ci
```

### Database migrations

```bash
cd backend
dotnet tool restore            # installs dotnet-ef from dotnet-tools.json
dotnet ef migrations add <Name> -p src/KulturRotasi.Infrastructure -s src/KulturRotasi.Api -o Persistence/Migrations
```

## Project structure

```
kultur-rotasi/
├─ backend/        open this folder in Rider (KulturRotasi.slnx)
│  ├─ src/        Domain · Application · Infrastructure · Api
│  └─ tests/      UnitTests · IntegrationTests
├─ frontend/       open this folder in WebStorm/Rider (Angular app)
├─ geoserver/     SLD styles and setup.sh (GeoServer configuration as code)
├─ docs/          ER diagram, UML class diagram, GeoServer guide (BPMN process coming)
├─ docker-compose.yml
└─ .github/workflows/ci.yml
```

## Roadmap

- [x] M0 Repository skeleton, Docker Compose, CI
- [x] M1 Domain model, EF Core, spatial data, seed data, ER diagram
- [x] M2 Spatial API: filtering, nearest, buffer, point-in-polygon, GeoJSON
- [x] M3 Angular + Leaflet map, Turkish and English UI
- [x] M4 Thematic map, heatmap, GeoJSON and KML import and export
- [x] M5 GeoServer WMS and WFS layers
- [x] M6 Authentication (JWT), roles, rate limiting, suggestion and approval workflow (API)
- [x] M7 Favourites, routes, SignalR notifications, Redis cache (API)
- [x] M8 Structured logging, health checks
- [x] Angular screens for accounts, suggestions, admin review, favourites and routes
- [ ] Azure deployment

## How it was built

The idea, technology choices and priorities are mine; the code was written with Claude Code. I set it up, ran it and its tests, and used it to learn ASP.NET Core and GIS.

## Data sources

- **Province boundaries:** [geoBoundaries](https://www.geoboundaries.org/) (gbOpen, TUR ADM1, 2021), derived from OpenStreetMap. © OpenStreetMap contributors, CC BY-SA 2.0.
- **Places:** a small, hand-curated sample written for this project. Coordinates are approximate.

## License

[MIT](LICENSE)
