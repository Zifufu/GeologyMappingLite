using GeologyMappingLite.Models;
using Microsoft.Maui.ApplicationModel;

namespace GeologyMappingLite.Services;

public class LocationService
{
    private readonly DataService _dataService;
    private CancellationTokenSource? _cts;
    private bool _isTracking;
    private GeoRoute? _currentRoute;
    private Task? _trackingTask;

    public event EventHandler<LocationUpdatedEventArgs>? LocationUpdated;
    public event EventHandler<RouteUpdatedEventArgs>? RouteUpdated;

    public bool IsTracking => _isTracking;

    public LocationService(DataService dataService)
    {
        _dataService = dataService;
    }

    public async Task<bool> StartTrackingAsync()
    {
        if (_isTracking) return false;

        var status = await Permissions.CheckStatusAsync<Permissions.LocationWhenInUse>();
        if (status != PermissionStatus.Granted)
        {
            status = await Permissions.RequestAsync<Permissions.LocationWhenInUse>();
            if (status != PermissionStatus.Granted)
            {
                return false;
            }
        }

        _isTracking = true;
        _cts = new CancellationTokenSource();

        _trackingTask = Task.Run(async () =>
        {
            try
            {
                var request = new GeolocationRequest(GeolocationAccuracy.High, TimeSpan.FromSeconds(1));
                
                var lastKnown = await GetLastKnownLocationSafeAsync();
                if (lastKnown != null)
                {
                    var routeNumber = await _dataService.GetNextRouteNumberAsync();
                    _currentRoute = new GeoRoute
                    {
                        Name = $"路线 {DateTime.Now:yyyyMMdd}",
                        RouteNumber = routeNumber,
                        IsRecording = true,
                        StartTime = DateTime.Now
                    };

                    AddWaypoint(lastKnown.Latitude, lastKnown.Longitude, lastKnown.Altitude, lastKnown.Accuracy, DateTime.Now);
                    OnRouteUpdated(new RouteUpdatedEventArgs(_currentRoute));
                }

                while (_isTracking && !_cts.Token.IsCancellationRequested)
                {
                    try
                    {
                        var position = await GetCurrentLocationSafeAsync();
                        if (position != null)
                        {
                            AddWaypoint(position.Latitude, position.Longitude, position.Altitude, position.Accuracy, DateTime.Now);
                            OnLocationUpdated(new LocationUpdatedEventArgs(position.Latitude, position.Longitude, position.Accuracy));
                        }
                    }
                    catch (OperationCanceledException)
                    {
                        break;
                    }
                    catch
                    {
                    }

                    await Task.Delay(2000, _cts.Token);
                }
            }
            catch
            {
            }
        }, _cts.Token);

        return true;
    }

    public async Task StopTrackingAsync()
    {
        _isTracking = false;
        _cts?.Cancel();

        try
        {
            if (_trackingTask != null)
            {
                await _trackingTask;
            }
        }
        catch
        {
        }

        _cts?.Dispose();
        _cts = null;
        _trackingTask = null;

        if (_currentRoute != null)
        {
            _currentRoute.IsRecording = false;
            _currentRoute.EndTime = DateTime.Now;
            await _dataService.AddRouteAsync(_currentRoute);
            OnRouteUpdated(new RouteUpdatedEventArgs(_currentRoute));
            _currentRoute = null;
        }
    }

    public GeoRoute? GetCurrentRoute()
    {
        return _currentRoute;
    }

    private void AddWaypoint(double latitude, double longitude, double? elevation, double? accuracy, DateTime timestamp)
    {
        if (_currentRoute == null) return;

        var waypoint = new RouteWaypoint
        {
            Latitude = latitude,
            Longitude = longitude,
            Elevation = elevation,
            Accuracy = accuracy,
            Timestamp = timestamp
        };

        var lastWaypoint = _currentRoute.Waypoints.LastOrDefault();
        if (lastWaypoint == null || 
            GetDistance(lastWaypoint.Latitude, lastWaypoint.Longitude, latitude, longitude) > 5)
        {
            _currentRoute.Waypoints.Add(waypoint);
        }
    }

    private double GetDistance(double lat1, double lon1, double lat2, double lon2)
    {
        var R = 6371000;
        var dLat = ToRadians(lat2 - lat1);
        var dLon = ToRadians(lon2 - lon1);
        var a = Math.Sin(dLat / 2) * Math.Sin(dLat / 2) +
                Math.Cos(ToRadians(lat1)) * Math.Cos(ToRadians(lat2)) *
                Math.Sin(dLon / 2) * Math.Sin(dLon / 2);
        var c = 2 * Math.Atan2(Math.Sqrt(a), Math.Sqrt(1 - a));
        return R * c;
    }

    private double ToRadians(double degrees)
    {
        return degrees * Math.PI / 180;
    }

    private void OnLocationUpdated(LocationUpdatedEventArgs e)
    {
        LocationUpdated?.Invoke(this, e);
    }

    private void OnRouteUpdated(RouteUpdatedEventArgs e)
    {
        RouteUpdated?.Invoke(this, e);
    }

    private async Task<LocationData?> GetLastKnownLocationSafeAsync()
    {
        try
        {
            var position = await Geolocation.Default.GetLastKnownLocationAsync();
            if (position != null)
            {
                return new LocationData(position.Latitude, position.Longitude, position.Altitude, position.Accuracy);
            }
        }
        catch
        {
        }
        return null;
    }

    private async Task<LocationData?> GetCurrentLocationSafeAsync()
    {
        using var cts = new CancellationTokenSource(TimeSpan.FromSeconds(10));
        try
        {
            var request = new GeolocationRequest(GeolocationAccuracy.High, TimeSpan.FromSeconds(5));
            var locationTask = Geolocation.Default.GetLocationAsync(request);
            var timeoutTask = Task.Delay(8000, cts.Token);

            var completedTask = await Task.WhenAny(locationTask, timeoutTask);

            if (completedTask == locationTask)
            {
                cts.Cancel(); // 取消超时等待
                var position = await locationTask;
                if (position != null)
                {
                    return new LocationData(position.Latitude, position.Longitude, position.Altitude, position.Accuracy);
                }
            }
            // 超时：locationTask 会在后台自行完成或取消
        }
        catch (OperationCanceledException)
        {
            // 超时，忽略
        }
        catch
        {
            // 其他错误，忽略
        }
        return null;
    }

    public async Task<LocationData?> GetCurrentLocationAsync()
    {
        try
        {
            var status = await Permissions.CheckStatusAsync<Permissions.LocationWhenInUse>();
            if (status != PermissionStatus.Granted)
            {
                status = await Permissions.RequestAsync<Permissions.LocationWhenInUse>();
                if (status != PermissionStatus.Granted)
                {
                    return null;
                }
            }

            // 优先获取最新的GPS定位，而不是缓存位置
            var current = await GetCurrentLocationSafeAsync();
            if (current != null)
            {
                return current;
            }

            // 回退到上次已知位置
            var lastKnown = await GetLastKnownLocationSafeAsync();
            if (lastKnown != null)
            {
                return lastKnown;
            }

            return null;
        }
        catch
        {
            return null;
        }
    }
}

public class LocationData
{
    public double Latitude { get; }
    public double Longitude { get; }
    public double? Altitude { get; }
    public double? Accuracy { get; }

    public LocationData(double latitude, double longitude, double? altitude, double? accuracy)
    {
        Latitude = latitude;
        Longitude = longitude;
        Altitude = altitude;
        Accuracy = accuracy;
    }
}

public class LocationUpdatedEventArgs : EventArgs
{
    public double Latitude { get; }
    public double Longitude { get; }
    public double? Accuracy { get; }

    public LocationUpdatedEventArgs(double latitude, double longitude, double? accuracy)
    {
        Latitude = latitude;
        Longitude = longitude;
        Accuracy = accuracy;
    }
}

public class RouteUpdatedEventArgs : EventArgs
{
    public GeoRoute Route { get; }

    public RouteUpdatedEventArgs(GeoRoute route)
    {
        Route = route;
    }
}