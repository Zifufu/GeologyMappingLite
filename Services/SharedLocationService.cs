namespace GeologyMappingLite.Services;

public class SharedLocationService
{
    private double _latitude;
    private double _longitude;
    private double? _accuracy;

    public event EventHandler? LocationChanged;

    public double Latitude
    {
        get => _latitude;
        set
        {
            _latitude = value;
            OnLocationChanged();
        }
    }

    public double Longitude
    {
        get => _longitude;
        set
        {
            _longitude = value;
            OnLocationChanged();
        }
    }

    public double? Accuracy
    {
        get => _accuracy;
        set
        {
            _accuracy = value;
            OnLocationChanged();
        }
    }

    public bool HasLocation => _latitude != 0 || _longitude != 0;

    private void OnLocationChanged()
    {
        LocationChanged?.Invoke(this, EventArgs.Empty);
    }
}