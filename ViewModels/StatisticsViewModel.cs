using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using CommunityToolkit.Mvvm.Messaging;
using GeologyMappingLite.Messages;
using GeologyMappingLite.Models;
using GeologyMappingLite.Services;

namespace GeologyMappingLite.ViewModels;

public partial class StatisticsViewModel : ObservableObject
{
    private readonly DataService _dataService;

    // ========== 聚合统计 ==========
    [ObservableProperty]
    private int _totalPoints;

    [ObservableProperty]
    private int _totalRoutes;

    [ObservableProperty]
    private int _totalPolygons;

    [ObservableProperty]
    private int _observationPointCount;

    [ObservableProperty]
    private int _structurePointCount;

    [ObservableProperty]
    private int _samplePointCount;

    [ObservableProperty]
    private int _photoPointCount;

    [ObservableProperty]
    private int _totalRouteWaypoints;

    [ObservableProperty]
    private double _totalRouteLength;

    // ========== 详细元素列表 ==========
    [ObservableProperty]
    private List<PointDetailItem> _pointDetails = new();

    [ObservableProperty]
    private List<RouteDetailItem> _routeDetails = new();

    [ObservableProperty]
    private List<PolygonDetailItem> _polygonDetails = new();

    // ========== 筛选 ==========
    [ObservableProperty]
    private int _listFilterIndex; // 0=全部, 1=点, 2=路线, 3=多边形

    [ObservableProperty]
    private bool _showPointsList = true;

    [ObservableProperty]
    private bool _showRoutesList = true;

    [ObservableProperty]
    private bool _showPolygonsList = true;

    public List<string> FilterOptions { get; } = new() { "全部", "地质点", "路线", "多边形" };

    // ========== 状态 ==========
    [ObservableProperty]
    private string _exportPath = string.Empty;

    [ObservableProperty]
    private string _statusMessage = string.Empty;

    [ObservableProperty]
    private bool _isBusy;

    public StatisticsViewModel(DataService dataService)
    {
        _dataService = dataService;
    }

    public async Task LoadStatisticsAsync()
    {
        if (IsBusy) return;
        IsBusy = true;

        try
        {
            var points = await _dataService.LoadPointsAsync();
            var routes = await _dataService.LoadRoutesAsync();
            var polygons = await _dataService.LoadPolygonsAsync();

            // 聚合统计
            TotalPoints = points.Count;
            TotalRoutes = routes.Count;
            TotalPolygons = polygons.Count;

            ObservationPointCount = points.Count(p => p.PointType == PointType.ObservationPoint);
            StructurePointCount = points.Count(p => p.PointType == PointType.StructurePoint);
            SamplePointCount = points.Count(p => p.PointType == PointType.SamplePoint);
            PhotoPointCount = points.Count(p => p.PointType == PointType.PhotoPoint);

            TotalRouteWaypoints = routes.Sum(r => r.Waypoints.Count);

            double totalLength = 0;
            foreach (var route in routes)
            {
                var waypoints = route.Waypoints;
                for (int i = 1; i < waypoints.Count; i++)
                {
                    totalLength += CalculateDistance(
                        waypoints[i - 1].Latitude, waypoints[i - 1].Longitude,
                        waypoints[i].Latitude, waypoints[i].Longitude);
                }
            }
            TotalRouteLength = totalLength / 1000.0;

            // 详细列表
            PointDetails = points.Select(p => new PointDetailItem
            {
                Point = p,
                TypeDisplay = p.PointType switch
                {
                    PointType.ObservationPoint => "🔴 观察点",
                    PointType.StructurePoint => "🔵 构造点",
                    PointType.SamplePoint => "🟢 样品点",
                    PointType.PhotoPoint => "🟣 照片点",
                    _ => "⚪ 未知"
                },
                LatStr = $"{p.Latitude:F6}",
                LonStr = $"{p.Longitude:F6}",
                ElevationStr = p.Elevation.HasValue ? $"{p.Elevation:F1}m" : "-",
                LithologyDisplay = string.IsNullOrWhiteSpace(p.Lithology) ? "-" : p.Lithology
            }).OrderByDescending(p => p.Point.CreatedAt).ToList();

            RouteDetails = routes.Select(r => new RouteDetailItem
            {
                Route = r,
                WaypointCount = r.Waypoints.Count,
                LengthKm = CalculateRouteLength(r) / 1000.0,
                DisplayName = string.IsNullOrWhiteSpace(r.Name) ? $"路线 {r.RouteNumber}" : r.Name,
                StartTimeStr = r.StartTime?.ToString("yyyy-MM-dd HH:mm") ?? "-",
            }).OrderByDescending(r => r.Route.CreatedAt).ToList();

            PolygonDetails = polygons.Select(p => new PolygonDetailItem
            {
                Polygon = p,
                VertexCount = p.Vertices.Count,
                DisplayColor = ParseColorSafe(p.FillColor),
                LithologyDisplay = string.IsNullOrWhiteSpace(p.Lithology) ? "未指定" : p.Lithology,
                CenterLat = p.Vertices.Count > 0 ? p.Vertices.Average(v => v.Latitude) : 0,
                CenterLon = p.Vertices.Count > 0 ? p.Vertices.Average(v => v.Longitude) : 0,
            }).OrderByDescending(p => p.Polygon.CreatedAt).ToList();

            StatusMessage = $"已加载 {TotalPoints} 个地质点, {TotalRoutes} 条路线, {TotalPolygons} 个多边形";
        }
        catch (Exception ex)
        {
            StatusMessage = $"加载失败: {ex.Message}";
        }
        finally
        {
            IsBusy = false;
        }
    }

    // ========== 筛选 ==========

    partial void OnListFilterIndexChanged(int value)
    {
        ShowPointsList = value == 0 || value == 1;
        ShowRoutesList = value == 0 || value == 2;
        ShowPolygonsList = value == 0 || value == 3;
    }

    // ========== 缩放到元素 ==========

    [RelayCommand]
    private async Task NavigateToPointAsync(PointDetailItem item)
    {
        WeakReferenceMessenger.Default.Send(new NavigateToPointMessage(
            new NavigateToPointMessage.NavigateTarget
            {
                Latitude = item.Point.Latitude,
                Longitude = item.Point.Longitude,
                PointName = item.Point.Name,
                Scale = 3000,
                SwitchTab = true
            }));
        StatusMessage = $"正在导航到 \"{item.Point.Name}\"...";
    }

    [RelayCommand]
    private async Task NavigateToRouteAsync(RouteDetailItem item)
    {
        if (item.Route.Waypoints.Count == 0) return;

        var firstWp = item.Route.Waypoints[0];
        WeakReferenceMessenger.Default.Send(new NavigateToPointMessage(
            new NavigateToPointMessage.NavigateTarget
            {
                Latitude = firstWp.Latitude,
                Longitude = firstWp.Longitude,
                PointName = item.DisplayName,
                Scale = GetScaleForRoute(item.Route),
                SwitchTab = true
            }));
        StatusMessage = $"正在导航到 \"{item.DisplayName}\"...";
    }

    [RelayCommand]
    private async Task NavigateToPolygonAsync(PolygonDetailItem item)
    {
        WeakReferenceMessenger.Default.Send(new NavigateToPointMessage(
            new NavigateToPointMessage.NavigateTarget
            {
                Latitude = item.CenterLat,
                Longitude = item.CenterLon,
                PointName = item.Polygon.Name,
                Scale = GetScaleForPolygon(item.Polygon),
                SwitchTab = true
            }));
        StatusMessage = $"正在导航到 \"{item.Polygon.Name}\"...";
    }

    // ========== 导入导出 ==========

    [RelayCommand]
    public async Task ExportDataAsync()
    {
        if (IsBusy) return;
        IsBusy = true;
        StatusMessage = "正在导出数据...";

        try
        {
            var filePath = await _dataService.ExportDataAsync();
            ExportPath = filePath;
            StatusMessage = $"导出成功！文件: {filePath}";

            await ShowAlert("导出成功", DataService.GetExportSuccessMessage(filePath), "确定");
        }
        catch (Exception ex)
        {
            StatusMessage = $"导出失败: {ex.Message}";
            await ShowAlert("导出失败", ex.Message, "确定");
        }
        finally
        {
            IsBusy = false;
        }
    }

    [RelayCommand]
    public async Task ImportDataAsync()
    {
        if (IsBusy) return;
        IsBusy = true;
        StatusMessage = "正在选择文件...";

        try
        {
            var result = await FilePicker.PickAsync(new PickOptions
            {
                PickerTitle = "选择要导入的 JSON 文件",
                FileTypes = new FilePickerFileType(new Dictionary<DevicePlatform, IEnumerable<string>>
                {
                    { DevicePlatform.WinUI, new[] { ".json" } },
                    { DevicePlatform.Android, new[] { "application/json" } }
                })
            });

            if (result != null)
            {
                StatusMessage = "正在导入数据...";
                var success = await _dataService.ImportDataAsync(result.FullPath);
                if (success)
                {
                    await LoadStatisticsAsync();
                    StatusMessage = "导入成功！";
                    WeakReferenceMessenger.Default.Send(new DataChangedMessage("import"));
                    await ShowAlert("导入成功", "数据已成功导入", "确定");
                }
                else
                {
                    StatusMessage = "导入失败：文件格式不正确";
                    await ShowAlert("导入失败", "无法导入文件，请检查文件格式", "确定");
                }
            }
            else
            {
                StatusMessage = "已取消导入";
            }
        }
        catch (Exception ex)
        {
            StatusMessage = $"导入失败: {ex.Message}";
            await ShowAlert("导入失败", $"错误: {ex.Message}", "确定");
        }
        finally
        {
            IsBusy = false;
        }
    }

    // ========== 清除数据 ==========

    [RelayCommand]
    public async Task ClearAllDataAsync()
    {
        var confirmed = await ShowConfirm("清除数据", "此操作将永久删除所有地质点、路线和多边形数据，不可恢复！\n\n确定要继续吗？", "清除全部", "取消");
        if (!confirmed) return;

        IsBusy = true;
        StatusMessage = "正在清除数据...";

        try
        {
            var points = await _dataService.LoadPointsAsync();
            foreach (var p in points.ToList())
                await _dataService.DeletePointAsync(p.Id);

            var routes = await _dataService.LoadRoutesAsync();
            foreach (var r in routes.ToList())
                await _dataService.DeleteRouteAsync(r.Id);

            var polygons = await _dataService.LoadPolygonsAsync();
            foreach (var p in polygons.ToList())
                await _dataService.DeletePolygonAsync(p.Id);

            await LoadStatisticsAsync();
            WeakReferenceMessenger.Default.Send(new DataChangedMessage("clear"));
            StatusMessage = "所有数据已清除";
        }
        catch (Exception ex)
        {
            StatusMessage = $"清除失败: {ex.Message}";
        }
        finally
        {
            IsBusy = false;
        }
    }

    // ========== 辅助方法 ==========

    private static double CalculateDistance(double lat1, double lon1, double lat2, double lon2)
    {
        const double R = 6371000;
        var dLat = (lat2 - lat1) * Math.PI / 180;
        var dLon = (lon2 - lon1) * Math.PI / 180;
        var a = Math.Sin(dLat / 2) * Math.Sin(dLat / 2) +
                Math.Cos(lat1 * Math.PI / 180) * Math.Cos(lat2 * Math.PI / 180) *
                Math.Sin(dLon / 2) * Math.Sin(dLon / 2);
        var c = 2 * Math.Atan2(Math.Sqrt(a), Math.Sqrt(1 - a));
        return R * c;
    }

    private static double CalculateRouteLength(GeoRoute route)
    {
        double length = 0;
        var waypoints = route.Waypoints;
        for (int i = 1; i < waypoints.Count; i++)
        {
            length += CalculateDistance(
                waypoints[i - 1].Latitude, waypoints[i - 1].Longitude,
                waypoints[i].Latitude, waypoints[i].Longitude);
        }
        return length;
    }

    private static double GetScaleForRoute(GeoRoute route)
    {
        if (route.Waypoints.Count < 2) return 5000;
        var lats = route.Waypoints.Select(w => w.Latitude);
        var lons = route.Waypoints.Select(w => w.Longitude);
        var latSpan = lats.Max() - lats.Min();
        var lonSpan = lons.Max() - lons.Min();
        return Math.Max(Math.Max(latSpan, lonSpan) * 111320 * 2, 3000);
    }

    private static double GetScaleForPolygon(GeoPolygon polygon)
    {
        if (polygon.Vertices.Count < 2) return 5000;
        var lats = polygon.Vertices.Select(v => v.Latitude);
        var lons = polygon.Vertices.Select(v => v.Longitude);
        var latSpan = lats.Max() - lats.Min();
        var lonSpan = lons.Max() - lons.Min();
        return Math.Max(Math.Max(latSpan, lonSpan) * 111320 * 2, 2000);
    }

    private static Color ParseColorSafe(string fillColor)
    {
        try { return Color.FromArgb(fillColor); }
        catch { return Colors.Gray; }
    }

    private async Task ShowAlert(string title, string message, string cancel)
    {
        var currentWindow = Application.Current?.Windows.FirstOrDefault();
        if (currentWindow?.Page != null)
            await currentWindow.Page.DisplayAlertAsync(title, message, cancel);
    }

    private async Task<bool> ShowConfirm(string title, string message, string accept, string cancel)
    {
        var currentWindow = Application.Current?.Windows.FirstOrDefault();
        if (currentWindow?.Page != null)
            return await currentWindow.Page.DisplayAlertAsync(title, message, accept, cancel);
        return false;
    }
}

// ========== 列表项模型 ==========

public class PointDetailItem
{
    public required GeoPoint Point { get; init; }
    public string TypeDisplay { get; set; } = string.Empty;
    public string LatStr { get; set; } = string.Empty;
    public string LonStr { get; set; } = string.Empty;
    public string ElevationStr { get; set; } = string.Empty;
    public string LithologyDisplay { get; set; } = string.Empty;
}

public class RouteDetailItem
{
    public required GeoRoute Route { get; init; }
    public int WaypointCount { get; set; }
    public double LengthKm { get; set; }
    public string DisplayName { get; set; } = string.Empty;
    public string StartTimeStr { get; set; } = string.Empty;
}

public class PolygonDetailItem
{
    public required GeoPolygon Polygon { get; init; }
    public int VertexCount { get; set; }
    public Color DisplayColor { get; set; } = Colors.Gray;
    public string LithologyDisplay { get; set; } = string.Empty;
    public double CenterLat { get; set; }
    public double CenterLon { get; set; }
}
