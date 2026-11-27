using Esri.ArcGISRuntime.Geometry;
using System.Text.Json.Serialization;

namespace GeologyMappingLite.Models;

public enum PolygonType
{
    [JsonPropertyName("outcrop")]
    Outcrop,

    [JsonPropertyName("fault")]
    Fault,

    [JsonPropertyName("contact")]
    Contact,

    [JsonPropertyName("area")]
    Area
}

public class GeoPolygon : GeoFeature
{
    [JsonPropertyName("polygonType")]
    public PolygonType PolygonType { get; set; } = PolygonType.Area;

    [JsonPropertyName("vertices")]
    public List<MapPointDto> Vertices { get; set; } = new();

    [JsonPropertyName("symbolColor")]
    public string SymbolColor { get; set; } = "#FF512BD4";

    /// <summary>
    /// 岩性（如"花岗岩"、"页岩"、"砂岩"等）
    /// </summary>
    [JsonPropertyName("lithology")]
    public string Lithology { get; set; } = string.Empty;

    /// <summary>
    /// 地层/组名（如"寒武系"、"侏罗系"、"茅口组"等）
    /// </summary>
    [JsonPropertyName("formation")]
    public string Formation { get; set; } = string.Empty;

    /// <summary>
    /// 填充色 ARGB（如 "#80FF0000" = 半透明红），用于地质图填色
    /// </summary>
    [JsonPropertyName("fillColor")]
    public string FillColor { get; set; } = "#80FF0000";

    [JsonIgnore]
    public override Geometry? Geometry
    {
        get
        {
            if (Vertices.Count < 3) return null;

            var points = Vertices.Select(v => new MapPoint(v.Longitude, v.Latitude, v.Elevation ?? 0, SpatialReferences.Wgs84)).ToList();
            return new Polygon(points);
        }
    }
}

public class MapPointDto
{
    [JsonPropertyName("latitude")]
    public double Latitude { get; set; }

    [JsonPropertyName("longitude")]
    public double Longitude { get; set; }

    [JsonPropertyName("elevation")]
    public double? Elevation { get; set; }
}