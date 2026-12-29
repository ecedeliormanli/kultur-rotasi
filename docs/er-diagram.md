# Entity–relationship diagram

Current database schema, from the EF Core model in
`backend/src/KulturRotasi.Infrastructure/Persistence`.

```mermaid
erDiagram
    Provinces ||--o{ Places : "contains"
    Places ||--|{ PlaceTranslations : "has text in"
    Users ||--o{ PlaceSuggestions : "suggests"
    Provinces ||--o{ PlaceSuggestions : "located in"
    PlaceSuggestions |o--o| Places : "becomes when approved"
    Users ||--o{ Favorites : "saves"
    Places ||--o{ Favorites : "saved as"
    Users ||--o{ Routes : "plans"
    Routes ||--|{ RouteStops : "visits in order"
    Places ||--o{ RouteStops : "is stop of"

    Provinces {
        int Id PK "licence plate code, 1-81"
        nvarchar(50) Name
        geography Boundary "polygon / multipolygon, SRID 4326"
    }

    Places {
        int Id PK "identity"
        nvarchar(100) Slug UK "e.g. ephesus"
        nvarchar(30) Type "Museum | ArchaeologicalSite | Monument | Palace"
        geography Location "point, SRID 4326"
        int ProvinceId FK
        bit IsUnescoWorldHeritage
    }

    PlaceTranslations {
        int PlaceId PK, FK
        varchar(2) LanguageCode PK "tr | en"
        nvarchar(200) Name
        nvarchar(2000) Description
    }

    Users {
        int Id PK
        nvarchar(256) Email UK "lower case"
        nvarchar(100) DisplayName
        varchar(200) PasswordHash "PBKDF2 (ASP.NET Core Identity format)"
        nvarchar(20) Role "User | Admin"
        datetimeoffset CreatedAt
    }

    PlaceSuggestions {
        int Id PK
        int SuggestedById FK
        varchar(2) LanguageCode
        nvarchar(200) Name
        nvarchar(2000) Description
        nvarchar(30) Type
        geography Location "point, SRID 4326"
        int ProvinceId FK "found by point-in-polygon"
        nvarchar(20) Status "Pending | Approved | Rejected"
        int ReviewedById FK "nullable"
        nvarchar(500) RejectionReason "nullable"
        int PlaceId FK "nullable, set on approval"
    }

    Favorites {
        int UserId PK, FK
        int PlaceId PK, FK
        datetimeoffset CreatedAt
    }

    Routes {
        int Id PK
        int UserId FK
        nvarchar(100) Name
        datetimeoffset UpdatedAt
    }

    RouteStops {
        int Id PK
        int RouteId FK
        int Position "1, 2, 3 ..."
        int PlaceId FK
    }
```

## Design notes

- **`geography` instead of `geometry`.** `geography` works on the curved earth, so `STDistance`
  returns metres and buffers are real circles. `geometry` treats coordinates as a flat plane,
  which is fine for small areas but distorts distances across a country.
- **Spatial indexes** on `Places.Location` and `Provinces.Boundary` are created in the
  migration with plain SQL, because EF Core cannot model them.
- **Translations in their own table.** Adding a language means adding rows, not columns.
  The primary key `(PlaceId, LanguageCode)` guarantees one text per language.
- **Province id is the plate code.** It is a natural, stable key that everyone in Türkiye knows,
  so the database does not generate it.
- **Suggestions are a separate table.** A suggested place stays out of `Places` (and every map query)
  until an admin approves it; approval creates the `Places` row and links it.
- **Route stops belong to the route.** EF Core maps them as an owned collection: they are saved,
  replaced and deleted together with their route.
