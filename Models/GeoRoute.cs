using Esri.ArcGISRuntime.Geometry;
using System.Text.Json.Serialization;

namespace GeologyMappingLite.Models;

public class GeoRoute : GeoFeature
{
    [JsonPropertyName("routeNumber")]
    public int RouteNumber { get; set; }

    [JsonPropertyName("waypoints")]
    public List<RouteWaypoint> Waypoints { get; set; } = new();

    [JsonPropertyName("observations")]
    public List<RouteObservation> Observations { get; set; } = new();

    [JsonPropertyName("isRecording")]
    public bool IsRecording { get; set; }

    [JsonPropertyName("startTime")]
    public DateTime? StartTime { get; set; }

    [JsonPropertyName("endTime")]
    public DateTime? EndTime { get; set; }

    [JsonIgnore]
    public override Geometry? Geometry
    {
        get
        {
            if (Waypoints.Count < 2) return null;

            var points = Waypoints.Select(w => new MapPoint(w.Longitude, w.Latitude, w.Elevation ?? 0, SpatialReferences.Wgs84)).ToList();
            return new Polyline(points);
        }
    }
}

public class RouteWaypoint
{
    [JsonPropertyName("latitude")]
    public double Latitude { get; set; }

    [JsonPropertyName("longitude")]
    public double Longitude { get; set; }

    [JsonPropertyName("elevation")]
    public double? Elevation { get; set; }

    [JsonPropertyName("timestamp")]
    public DateTime Timestamp { get; set; } = DateTime.Now;

    [JsonPropertyName("accuracy")]
    public double? Accuracy { get; set; }
}

public class RouteObservation
{
    [JsonPropertyName("latitude")]
    public double Latitude { get; set; }

    [JsonPropertyName("longitude")]
    public double Longitude { get; set; }

    [JsonPropertyName("text")]
    public string Text { get; set; } = string.Empty;

    [JsonPropertyName("photoPaths")]
    public List<string> PhotoPaths { get; set; } = new();

    [JsonPropertyName("timestamp")]
    public DateTime Timestamp { get; set; } = DateTime.Now;
}