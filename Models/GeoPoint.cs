using Esri.ArcGISRuntime.Geometry;
using System.ComponentModel;
using System.Runtime.CompilerServices;
using System.Text.Json.Serialization;

namespace GeologyMappingLite.Models;

public enum PointType
{
    [JsonPropertyName("observation")]
    ObservationPoint,

    [JsonPropertyName("structure")]
    StructurePoint,

    [JsonPropertyName("sample")]
    SamplePoint,

    [JsonPropertyName("photo")]
    PhotoPoint
}

public class GeoPoint : GeoFeature, INotifyPropertyChanged
{
    [JsonPropertyName("pointType")]
    public PointType PointType { get; set; } = PointType.ObservationPoint;

    [JsonPropertyName("latitude")]
    public double Latitude { get; set; }

    [JsonPropertyName("longitude")]
    public double Longitude { get; set; }

    [JsonPropertyName("elevation")]
    public double? Elevation { get; set; }

    [JsonPropertyName("accuracy")]
    public double? Accuracy { get; set; }

    [JsonPropertyName("pointNumber")]
    public int PointNumber { get; set; }

    [JsonPropertyName("stratum")]
    public string Stratum { get; set; } = string.Empty;

    [JsonPropertyName("lithology")]
    public string Lithology { get; set; } = string.Empty;

    [JsonPropertyName("structure")]
    public string Structure { get; set; } = string.Empty;

    [JsonPropertyName("photoPaths")]
    public List<string> PhotoPaths { get; set; } = new();

    [JsonPropertyName("notes")]
    public string Notes { get; set; } = string.Empty;

    private bool _isSelected;

    [JsonIgnore]
    public bool IsSelected
    {
        get => _isSelected;
        set
        {
            if (_isSelected != value)
            {
                _isSelected = value;
                OnPropertyChanged();
            }
        }
    }

    [JsonIgnore]
    public override Geometry? Geometry => new MapPoint(Longitude, Latitude, Elevation ?? 0, SpatialReferences.Wgs84);

    public event PropertyChangedEventHandler? PropertyChanged;

    protected virtual void OnPropertyChanged([CallerMemberName] string? propertyName = null)
    {
        PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(propertyName));
    }
}