using KulturRotasi.Application.Places;
using KulturRotasi.Application.Provinces;
using KulturRotasi.Application.Routes;
using KulturRotasi.Domain.Common;
using NetTopologySuite.Features;
using NetTopologySuite.Geometries;

namespace KulturRotasi.Api.Infrastructure;

/// <summary>
/// Builds GeoJSON (RFC 7946) feature collections, the format Leaflet, OpenLayers, QGIS and GeoServer all read.
/// Each feature is a geometry plus a flat set of properties.
/// </summary>
internal static class GeoJsonMapper
{
    public const string ContentType = "application/geo+json";

    public static FeatureCollection ToFeatureCollection(IEnumerable<PlaceSummaryDto> places)
    {
        var collection = new FeatureCollection();
        foreach (var place in places)
        {
            collection.Add(new Feature(
                Geo.CreatePoint(place.Latitude, place.Longitude),
                new AttributesTable
                {
                    { "id", place.Id },
                    { "slug", place.Slug },
                    { "name", place.Name },
                    { "type", place.Type.ToString() },
                    { "provinceId", place.ProvinceId },
                    { "provinceName", place.ProvinceName },
                    { "isUnescoWorldHeritage", place.IsUnescoWorldHeritage },
                }));
        }

        return collection;
    }

    /// <summary>A route as one LineString (the path) followed by a numbered Point per stop.</summary>
    public static FeatureCollection ToFeatureCollection(RouteDetailsDto route)
    {
        var path = Geo.Factory.CreateLineString(route.Stops
            .Select(s => new Coordinate(s.Place.Longitude, s.Place.Latitude))
            .ToArray());

        var collection = new FeatureCollection
        {
            new Feature(path, new AttributesTable
            {
                { "routeId", route.Id },
                { "name", route.Name },
                { "totalDistanceKm", route.TotalDistanceKm },
            }),
        };

        foreach (var stop in route.Stops)
        {
            collection.Add(new Feature(
                Geo.CreatePoint(stop.Place.Latitude, stop.Place.Longitude),
                new AttributesTable
                {
                    { "position", stop.Position },
                    { "slug", stop.Place.Slug },
                    { "name", stop.Place.Name },
                    { "distanceFromPreviousKm", stop.DistanceFromPreviousKm },
                }));
        }

        return collection;
    }

    public static FeatureCollection ToFeatureCollection(IEnumerable<ProvinceBoundaryDto> provinces)
    {
        var collection = new FeatureCollection();
        foreach (var province in provinces)
        {
            collection.Add(new Feature(
                province.Boundary,
                new AttributesTable
                {
                    { "plateCode", province.PlateCode },
                    { "name", province.Name },
                    { "placeCount", province.PlaceCount },
                }));
        }

        return collection;
    }
}
