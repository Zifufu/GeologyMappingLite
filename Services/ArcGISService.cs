using Esri.ArcGISRuntime.Geometry;
using Esri.ArcGISRuntime.Mapping;
using Esri.ArcGISRuntime.Symbology;
using Esri.ArcGISRuntime.UI;
using GeologyMappingLite.Models;

namespace GeologyMappingLite.Services;

public class ArcGISService
{
    public Esri.ArcGISRuntime.Mapping.Map CreateMap()
    {
        return new Esri.ArcGISRuntime.Mapping.Map(BasemapStyle.ArcGISImagery);
    }

    public Basemap GetBasemap(string type)
    {
        return type switch
        {
            "影像" => new Basemap(BasemapStyle.ArcGISImagery),
            "街道" => new Basemap(BasemapStyle.ArcGISStreets),
            "地形" => new Basemap(BasemapStyle.ArcGISTopographic),
            "灰度" => new Basemap(BasemapStyle.ArcGISLightGray),
            _ => new Basemap(BasemapStyle.ArcGISImagery)
        };
    }

    public Graphic CreatePointGraphic(GeoPoint point)
    {
        var mapPoint = new MapPoint(point.Longitude, point.Latitude, SpatialReferences.Wgs84);
        var symbol = GetPointSymbol(point.PointType);
        return new Graphic(mapPoint, symbol);
    }

    public Graphic CreateRouteGraphic(GeoRoute route)
    {
        if (route.Geometry == null) return new Graphic();

        var symbol = new SimpleLineSymbol(SimpleLineSymbolStyle.Solid, System.Drawing.Color.Red, 3);
        return new Graphic(route.Geometry, symbol);
    }

    public Graphic CreatePolygonGraphic(GeoPolygon polygon)
    {
        if (polygon.Geometry == null) return new Graphic();

        var fillColor = ParseColor(polygon.FillColor, System.Drawing.Color.FromArgb(80, 255, 0, 0));
        var outlineColor = System.Drawing.Color.FromArgb(
            Math.Min(255, fillColor.A + 80),
            fillColor.R, fillColor.G, fillColor.B);

        var fillSymbol = new SimpleFillSymbol(
            SimpleFillSymbolStyle.Solid,
            fillColor,
            new SimpleLineSymbol(SimpleLineSymbolStyle.Solid, System.Drawing.Color.Black, 2));

        return new Graphic(polygon.Geometry, fillSymbol);
    }

    /// <summary>
    /// 解析 ARGB 十六进制颜色字符串（如 "#80FF0000"）
    /// </summary>
    private static System.Drawing.Color ParseColor(string hex, System.Drawing.Color fallback)
    {
        try
        {
            if (string.IsNullOrWhiteSpace(hex)) return fallback;
            hex = hex.TrimStart('#');
            if (hex.Length == 6) hex = "FF" + hex; // 默认不透明
            if (hex.Length != 8) return fallback;

            var a = Convert.ToByte(hex[..2], 16);
            var r = Convert.ToByte(hex[2..4], 16);
            var g = Convert.ToByte(hex[4..6], 16);
            var b = Convert.ToByte(hex[6..8], 16);
            return System.Drawing.Color.FromArgb(a, r, g, b);
        }
        catch
        {
            return fallback;
        }
    }

    private Symbol GetPointSymbol(PointType pointType)
    {
        var color = pointType switch
        {
            PointType.ObservationPoint => System.Drawing.Color.Red,
            PointType.StructurePoint => System.Drawing.Color.Blue,
            PointType.SamplePoint => System.Drawing.Color.Green,
            PointType.PhotoPoint => System.Drawing.Color.Purple,
            _ => System.Drawing.Color.Black
        };

        return new SimpleMarkerSymbol(SimpleMarkerSymbolStyle.Circle, color, 15);
    }
}