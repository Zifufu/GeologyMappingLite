using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using CommunityToolkit.Mvvm.Messaging;
using Esri.ArcGISRuntime.Geometry;
using Esri.ArcGISRuntime.Mapping;
using Esri.ArcGISRuntime.Maui;
using Esri.ArcGISRuntime.Symbology;
using Esri.ArcGISRuntime.UI;
using GeologyMappingLite.Messages;
using GeologyMappingLite.Models;
using GeologyMappingLite.Services;

namespace GeologyMappingLite.ViewModels;

public partial class MapViewModel : ObservableObject
{
    private readonly ArcGISService _arcGISService;
    private readonly DataService _dataService;
    private readonly LocationService _locationService;
    private readonly SharedLocationService _sharedLocationService;
    private readonly LithologyColorService _lithologyColorService;

    [ObservableProperty]
    private Esri.ArcGISRuntime.Mapping.Map _map;

    [ObservableProperty]
    private bool _isTracking;

    [ObservableProperty]
    private string _trackingStatus = "开始轨迹记录";

    [ObservableProperty]
    private double _currentLatitude;

    [ObservableProperty]
    private double _currentLongitude;

    [ObservableProperty]
    private double? _currentAccuracy;

    [ObservableProperty]
    private bool _showPointsLayer = true;

    [ObservableProperty]
    private bool _showRoutesLayer = true;

    [ObservableProperty]
    private bool _showPolygonsLayer = true;

    [ObservableProperty]
    private int _basemapIndex = 0;

    [ObservableProperty]
    private bool _isDrawingPolygon;

    [ObservableProperty]
    private string _drawingStatus = "开始绘制多边形";

    [ObservableProperty]
    private int _drawingVertexCount;

    private GraphicsOverlay? _pointsOverlay;
    private GraphicsOverlay? _routesOverlay;
    private GraphicsOverlay? _polygonsOverlay;
    private GraphicsOverlay? _currentRouteOverlay;
    private GraphicsOverlay? _locationOverlay;
    private GraphicsOverlay? _drawingOverlay;
    private MapView? _mapView;
    private bool _hasAutoLocated;
    private readonly List<MapPoint> _drawingVertices = new();

    public List<string> BasemapOptions { get; } = new() { "影像", "街道", "地形", "灰度" };

    public MapViewModel(ArcGISService arcGISService, DataService dataService, LocationService locationService, SharedLocationService sharedLocationService, LithologyColorService lithologyColorService)
    {
        _arcGISService = arcGISService;
        _dataService = dataService;
        _locationService = locationService;
        _sharedLocationService = sharedLocationService;
        _lithologyColorService = lithologyColorService;

        _map = _arcGISService.CreateMap();

        _locationService.LocationUpdated += OnLocationUpdated;
        _locationService.RouteUpdated += OnRouteUpdated;

        WeakReferenceMessenger.Default.Register<DataChangedMessage>(this, async (_, message) =>
        {
            await MainThread.InvokeOnMainThreadAsync(async () =>
            {
                await RefreshDataAsync();
            });
        });

        WeakReferenceMessenger.Default.Register<NavigateToPointMessage>(this, async (_, message) =>
        {
            await MainThread.InvokeOnMainThreadAsync(async () =>
            {
                // 如果需要切换 Tab，先切换到地图页
                if (message.Value.SwitchTab)
                {
                    await Shell.Current.GoToAsync("//MapPage");
                }
                await CenterOnCoordinateAsync(message.Value.Latitude, message.Value.Longitude, message.Value.Scale);
            });
        });

        // 监听多边形编辑完成消息
        WeakReferenceMessenger.Default.Register<PolygonEditCompletedMessage>(this, async (_, message) =>
        {
            await MainThread.InvokeOnMainThreadAsync(async () =>
            {
                await HandlePolygonEditCompletedAsync(message.Value);
            });
        });
    }

    public void SetMapView(MapView mapView)
    {
        _mapView = mapView;
    }

    public async Task InitializeAsync()
    {
        // 每次 OnAppearing 都确保 overlay 在 MapView 中（Tab 切换时 MapView 可能清空 GraphicsOverlays）
        if (_mapView != null)
        {
            _pointsOverlay = EnsureOverlayInMapView(_pointsOverlay, "Points");
            _routesOverlay = EnsureOverlayInMapView(_routesOverlay, "Routes");
            _polygonsOverlay = EnsureOverlayInMapView(_polygonsOverlay, "Polygons");
            _currentRouteOverlay = EnsureOverlayInMapView(_currentRouteOverlay, "CurrentRoute");
            _locationOverlay = EnsureOverlayInMapView(_locationOverlay, "Location");
            _drawingOverlay = EnsureOverlayInMapView(_drawingOverlay, "Drawing");
        }

        await LoadAllDataAsync();
        await AutoGetLocationAsync();
    }

    /// <summary>
    /// 确保 GraphicsOverlay 存在于 MapView 的 GraphicsOverlays 集合中。
    /// 如果不存在（页面切换后被清空），重新创建并添加。
    /// </summary>
    private GraphicsOverlay EnsureOverlayInMapView(GraphicsOverlay? cached, string id)
    {
        if (_mapView == null) return cached ?? new GraphicsOverlay { Id = id };

        // 先尝试从 MapView 中查找已有的 overlay（页面切换后可能已被清空）
        var overlays = _mapView.GraphicsOverlays;
        if (overlays == null) return cached ?? new GraphicsOverlay { Id = id };

        foreach (var g in overlays)
        {
            if (g.Id == id) return g;
        }

        // MapView 中没有，重新创建并添加
        var overlay = new GraphicsOverlay { Id = id };
        overlays.Add(overlay);
        return overlay;
    }

    private async Task AutoGetLocationAsync()
    {
        try
        {
            var position = await _locationService.GetCurrentLocationAsync();
            if (position != null)
            {
                CurrentLatitude = position.Latitude;
                CurrentLongitude = position.Longitude;
                CurrentAccuracy = position.Accuracy;

                _sharedLocationService.Latitude = position.Latitude;
                _sharedLocationService.Longitude = position.Longitude;
                _sharedLocationService.Accuracy = position.Accuracy;

                UpdateLocationMarker(position.Latitude, position.Longitude, position.Accuracy);

                // 仅在首次定位时自动缩放到当前位置
                if (!_hasAutoLocated && _mapView != null)
                {
                    var point = new MapPoint(position.Longitude, position.Latitude, SpatialReferences.Wgs84);
                    await _mapView.SetViewpointAsync(new Viewpoint(point, 10000));
                    _hasAutoLocated = true;
                }
            }
        }
        catch
        {
        }
    }

    public async Task LoadAllDataAsync()
    {
        await LoadPointsAsync();
        await LoadRoutesAsync();
        await LoadPolygonsAsync();
    }

    private async Task LoadPointsAsync()
    {
        if (_pointsOverlay == null) return;

        _pointsOverlay.Graphics.Clear();
        var points = await _dataService.LoadPointsAsync();

        foreach (var point in points)
        {
            var graphic = _arcGISService.CreatePointGraphic(point);
            _pointsOverlay.Graphics.Add(graphic);
        }

        // 强制切换可见性以触发地图重新渲染（修复 WinUI 缓存残留）
        _pointsOverlay.IsVisible = false;
        _pointsOverlay.IsVisible = ShowPointsLayer;
    }

    private async Task LoadRoutesAsync()
    {
        if (_routesOverlay == null) return;

        _routesOverlay.Graphics.Clear();
        var routes = await _dataService.LoadRoutesAsync();

        foreach (var route in routes)
        {
            if (route.Geometry != null)
            {
                var graphic = _arcGISService.CreateRouteGraphic(route);
                _routesOverlay.Graphics.Add(graphic);
            }
        }

        // 强制切换可见性以触发地图重新渲染
        _routesOverlay.IsVisible = false;
        _routesOverlay.IsVisible = ShowRoutesLayer;
    }

    private async Task LoadPolygonsAsync()
    {
        if (_polygonsOverlay == null) return;

        _polygonsOverlay.Graphics.Clear();
        var polygons = await _dataService.LoadPolygonsAsync();

        foreach (var polygon in polygons)
        {
            if (polygon.Geometry != null)
            {
                var graphic = _arcGISService.CreatePolygonGraphic(polygon);
                _polygonsOverlay.Graphics.Add(graphic);
            }
        }

        // 强制切换可见性以触发地图重新渲染
        _polygonsOverlay.IsVisible = false;
        _polygonsOverlay.IsVisible = ShowPolygonsLayer;
    }

    [RelayCommand]
    public async Task ToggleTrackingAsync()
    {
        if (IsTracking)
        {
            await _locationService.StopTrackingAsync();
            IsTracking = false;
            TrackingStatus = "开始轨迹记录";
        }
        else
        {
            var success = await _locationService.StartTrackingAsync();
            if (success)
            {
                IsTracking = true;
                TrackingStatus = "停止轨迹记录";
            }
            else
            {
                await ShowAlert("权限不足", "无法获取定位权限，请在系统设置中开启", "确定");
            }
        }
    }

    [RelayCommand]
    public async Task CenterOnLocationAsync()
    {
        var position = await _locationService.GetCurrentLocationAsync();
        if (position != null)
        {
            CurrentLatitude = position.Latitude;
            CurrentLongitude = position.Longitude;
            CurrentAccuracy = position.Accuracy;

            _sharedLocationService.Latitude = position.Latitude;
            _sharedLocationService.Longitude = position.Longitude;
            _sharedLocationService.Accuracy = position.Accuracy;

            UpdateLocationMarker(position.Latitude, position.Longitude, position.Accuracy);

            if (_mapView != null)
            {
                var point = new MapPoint(position.Longitude, position.Latitude, SpatialReferences.Wgs84);
                await _mapView.SetViewpointAsync(new Viewpoint(point, 10000));
            }
        }
        else
        {
            await ShowAlert("无法定位", "请检查定位权限或GPS信号", "确定");
        }
    }

    public async Task CenterOnCoordinateAsync(double latitude, double longitude, double scale = 5000)
    {
        if (_mapView != null)
        {
            var point = new MapPoint(longitude, latitude, SpatialReferences.Wgs84);
            await _mapView.SetViewpointAsync(new Viewpoint(point, scale));
        }
    }

    [RelayCommand]
    public void ChangeBasemap(int index)
    {
        BasemapIndex = index;

        var basemapTypes = new[] { "影像", "街道", "地形", "灰度" };
        if (index >= 0 && index < basemapTypes.Length)
        {
            Map.Basemap = _arcGISService.GetBasemap(basemapTypes[index]);
        }
    }

    [RelayCommand]
    public async Task RefreshDataAsync()
    {
        await LoadAllDataAsync();
    }

    public async Task HandleMapTappedAsync(Esri.ArcGISRuntime.Maui.GeoViewInputEventArgs e)
    {
        try
        {
            var mapPoint = e.Location;
            if (mapPoint == null) return;

            var wgs84 = GeometryEngine.Project(mapPoint, SpatialReferences.Wgs84) as MapPoint;
            if (wgs84 == null) return;

            // 多边形绘制模式
            if (IsDrawingPolygon)
            {
                await HandleDrawingTapAsync(wgs84);
                return;
            }

            var lat = wgs84.Y;
            var lon = wgs84.X;

            // 弹出输入框，让用户输入地质点名称
            var currentWindow = Application.Current?.Windows.FirstOrDefault();
            if (currentWindow?.Page == null) return;

            var name = await currentWindow.Page.DisplayPromptAsync(
                "添加地质点",
                $"坐标: {lat:F6}, {lon:F6}\n请输入地质点名称:",
                "添加", "取消",
                placeholder: $"观察点 {await _dataService.GetNextPointNumberAsync()}");

            if (string.IsNullOrWhiteSpace(name)) return;

            var point = new Models.GeoPoint
            {
                Name = name,
                PointType = Models.PointType.ObservationPoint,
                Latitude = lat,
                Longitude = lon,
                PointNumber = await _dataService.GetNextPointNumberAsync()
            };

            await _dataService.AddPointAsync(point);
            await LoadPointsAsync();

            WeakReferenceMessenger.Default.Send(new Messages.DataChangedMessage("points"));

            await ShowAlert("添加成功", $"地质点 \"{name}\" 已添加", "确定");
        }
        catch (Exception ex)
        {
            await ShowAlert("添加失败", ex.Message, "确定");
        }
    }

    /// <summary>
    /// 处理多边形绘制模式下的点击——添加顶点到正在绘制的多边形
    /// </summary>
    private async Task HandleDrawingTapAsync(MapPoint wgs84)
    {
        _drawingVertices.Add(wgs84);
        DrawingVertexCount = _drawingVertices.Count;

        // 实时预览：用虚线显示当前顶点和多边形边界
        if (_drawingOverlay != null)
        {
            _drawingOverlay.Graphics.Clear();

            // 显示顶点
            foreach (var v in _drawingVertices)
            {
                var vertexSymbol = new SimpleMarkerSymbol(SimpleMarkerSymbolStyle.Circle, System.Drawing.Color.White, 10);
                var vertexOutline = new SimpleMarkerSymbol(SimpleMarkerSymbolStyle.Circle, System.Drawing.Color.Black, 12);
                _drawingOverlay.Graphics.Add(new Graphic(v, vertexOutline));
                _drawingOverlay.Graphics.Add(new Graphic(v, vertexSymbol));
            }

            // 如果至少2个顶点，显示预览线
            if (_drawingVertices.Count >= 2)
            {
                var previewLine = new Polyline(_drawingVertices);
                var lineSymbol = new SimpleLineSymbol(SimpleLineSymbolStyle.Dash, System.Drawing.Color.Yellow, 2);
                _drawingOverlay.Graphics.Add(new Graphic(previewLine, lineSymbol));

                // 闭合预览线（从最后一个点到第一个点）
                var closeLine = new Polyline(new[] { _drawingVertices[^1], _drawingVertices[0] });
                var closeSymbol = new SimpleLineSymbol(SimpleLineSymbolStyle.Dash, System.Drawing.Color.Gray, 1);
                _drawingOverlay.Graphics.Add(new Graphic(closeLine, closeSymbol));
            }
        }

        DrawingStatus = $"已添加 {_drawingVertices.Count} 个顶点（点击地图继续添加，或点击按钮完成）";
    }

    [RelayCommand]
    public async Task ToggleDrawingAsync()
    {
        if (IsDrawingPolygon)
        {
            await FinishDrawingAsync();
        }
        else
        {
            StartDrawing();
        }
    }

    private void StartDrawing()
    {
        IsDrawingPolygon = true;
        _drawingVertices.Clear();
        DrawingVertexCount = 0;
        DrawingStatus = "🔴 绘制模式：点击地图添加顶点，完成后点击「完成绘制」";

        if (_drawingOverlay != null)
            _drawingOverlay.Graphics.Clear();
    }

    private async Task FinishDrawingAsync()
    {
        if (_drawingVertices.Count < 3)
        {
            await ShowAlert("顶点不足", "至少需要3个顶点才能构成多边形。请继续点击地图添加顶点，或再次点击按钮取消。", "确定");
            IsDrawingPolygon = false;
            _drawingVertices.Clear();
            DrawingVertexCount = 0;
            DrawingStatus = "开始绘制多边形";
            _drawingOverlay?.Graphics.Clear();
            return;
        }

        // 导航到多边形编辑页面（自定义命名、颜色选择）
        // 顶点数据保留在 _drawingVertices 中，等编辑完成后由 HandlePolygonEditCompletedAsync 处理
        var vertexCount = _drawingVertices.Count;
        // 尝试推断默认岩性（从已有的多边形中找最常见的岩性）
        var defaultLithology = "";
        try
        {
            var existing = await _dataService.LoadPolygonsAsync();
            var mostCommon = existing
                .Where(p => !string.IsNullOrWhiteSpace(p.Lithology))
                .GroupBy(p => p.Lithology.Trim())
                .OrderByDescending(g => g.Count())
                .FirstOrDefault();
            if (mostCommon != null)
                defaultLithology = mostCommon.Key;
        }
        catch { }

        await Shell.Current.GoToAsync($"PolygonEditPage?vertexCount={vertexCount}&lithology={Uri.EscapeDataString(defaultLithology)}");
    }

    /// <summary>
    /// 处理多边形编辑页面返回的结果
    /// </summary>
    private async Task HandlePolygonEditCompletedAsync(PolygonEditResult result)
    {
        if (result.IsCancelled)
        {
            // 用户取消，丢弃顶点
            IsDrawingPolygon = false;
            _drawingVertices.Clear();
            DrawingVertexCount = 0;
            DrawingStatus = "开始绘制多边形";
            _drawingOverlay?.Graphics.Clear();
            return;
        }

        // 创建多边形
        var polygon = new GeoPolygon
        {
            Name = result.Name,
            PolygonType = PolygonType.Area,
            Lithology = result.Lithology,
            Formation = result.Formation,
            FillColor = result.FillColor,
            Vertices = _drawingVertices.Select(v => new MapPointDto
            {
                Latitude = v.Y,
                Longitude = v.X
            }).ToList()
        };

        await _dataService.AddPolygonAsync(polygon);
        await LoadPolygonsAsync();
        WeakReferenceMessenger.Default.Send(new DataChangedMessage("polygons"));

        // 清理绘制状态
        IsDrawingPolygon = false;
        _drawingVertices.Clear();
        DrawingVertexCount = 0;
        DrawingStatus = "开始绘制多边形";
        _drawingOverlay?.Graphics.Clear();

        await ShowAlert("绘制完成",
            $"多边形 \"{result.Name}\" 已保存！\n岩性: {(string.IsNullOrWhiteSpace(result.Lithology) ? "未指定" : result.Lithology)}\n地层: {(string.IsNullOrWhiteSpace(result.Formation) ? "未指定" : result.Formation)}",
            "确定");
    }

    [RelayCommand]
    public void CancelDrawing()
    {
        IsDrawingPolygon = false;
        _drawingVertices.Clear();
        DrawingVertexCount = 0;
        DrawingStatus = "开始绘制多边形";
        _drawingOverlay?.Graphics.Clear();
    }

    [RelayCommand]
    public async Task AddDemoRouteAsync()
    {
        try
        {
            double centerLat = CurrentLatitude != 0 ? CurrentLatitude : 30.5928;
            double centerLon = CurrentLongitude != 0 ? CurrentLongitude : 114.3055;

            var waypoints = new List<RouteWaypoint>
            {
                new RouteWaypoint { Latitude = centerLat, Longitude = centerLon, Timestamp = DateTime.Now },
                new RouteWaypoint { Latitude = centerLat + 0.002, Longitude = centerLon + 0.002, Timestamp = DateTime.Now.AddMinutes(5) },
                new RouteWaypoint { Latitude = centerLat + 0.003, Longitude = centerLon, Timestamp = DateTime.Now.AddMinutes(10) },
                new RouteWaypoint { Latitude = centerLat + 0.002, Longitude = centerLon - 0.002, Timestamp = DateTime.Now.AddMinutes(15) },
                new RouteWaypoint { Latitude = centerLat, Longitude = centerLon - 0.003, Timestamp = DateTime.Now.AddMinutes(20) },
                new RouteWaypoint { Latitude = centerLat - 0.001, Longitude = centerLon, Timestamp = DateTime.Now.AddMinutes(25) }
            };

            var routeNumber = await _dataService.GetNextRouteNumberAsync();
            var route = new GeoRoute
            {
                Name = $"测试路线 {routeNumber}",
                RouteNumber = routeNumber,
                Waypoints = waypoints,
                IsRecording = false,
                StartTime = DateTime.Now,
                EndTime = DateTime.Now.AddMinutes(30)
            };

            await _dataService.AddRouteAsync(route);
            await LoadRoutesAsync();

            WeakReferenceMessenger.Default.Send(new DataChangedMessage("routes"));

            await ShowAlert("测试路线添加成功", "已在地图中心添加一条演示路线", "确定");
        }
        catch (Exception ex)
        {
            await ShowAlert("错误", $"添加失败: {ex.Message}", "确定");
        }
    }

    private void OnLocationUpdated(object? sender, LocationUpdatedEventArgs e)
    {
        MainThread.BeginInvokeOnMainThread(() =>
        {
            CurrentLatitude = e.Latitude;
            CurrentLongitude = e.Longitude;
            CurrentAccuracy = e.Accuracy;

            _sharedLocationService.Latitude = e.Latitude;
            _sharedLocationService.Longitude = e.Longitude;
            _sharedLocationService.Accuracy = e.Accuracy;

            UpdateLocationMarker(e.Latitude, e.Longitude, e.Accuracy);
        });
    }

    private void UpdateLocationMarker(double latitude, double longitude, double? accuracy)
    {
        if (_locationOverlay == null) return;

        _locationOverlay.Graphics.Clear();

        var mapPoint = new MapPoint(longitude, latitude, SpatialReferences.Wgs84);
        var symbol = new SimpleMarkerSymbol(SimpleMarkerSymbolStyle.Circle, System.Drawing.Color.Blue, 20);
        var graphic = new Graphic(mapPoint, symbol);
        _locationOverlay.Graphics.Add(graphic);

        if (accuracy.HasValue)
        {
            var accuracyPolygon = new PolygonBuilder(SpatialReferences.Wgs84);
            var radiusInDegrees = accuracy.Value / 111320;
            for (int i = 0; i < 360; i += 10)
            {
                var angle = i * Math.PI / 180;
                var lat = latitude + radiusInDegrees * Math.Cos(angle);
                var lon = longitude + radiusInDegrees * Math.Sin(angle);
                accuracyPolygon.AddPoint(new MapPoint(lon, lat));
            }
            var accuracyGraphic = new Graphic(accuracyPolygon.ToGeometry(),
                new SimpleFillSymbol(SimpleFillSymbolStyle.Solid, 
                    System.Drawing.Color.FromArgb(50, 0, 0, 255), 
                    new SimpleLineSymbol(SimpleLineSymbolStyle.Solid, System.Drawing.Color.Blue, 2)));
            _locationOverlay.Graphics.Add(accuracyGraphic);
        }
    }

    private void OnRouteUpdated(object? sender, RouteUpdatedEventArgs e)
    {
        if (_currentRouteOverlay == null) return;

        MainThread.BeginInvokeOnMainThread(() =>
        {
            _currentRouteOverlay.Graphics.Clear();

            if (e.Route.Geometry != null)
            {
                var graphic = _arcGISService.CreateRouteGraphic(e.Route);
                _currentRouteOverlay.Graphics.Add(graphic);
            }
        });
    }

    partial void OnShowPointsLayerChanged(bool value)
    {
        if (_pointsOverlay != null)
            _pointsOverlay.IsVisible = value;
    }

    partial void OnShowRoutesLayerChanged(bool value)
    {
        if (_routesOverlay != null)
            _routesOverlay.IsVisible = value;
    }

    partial void OnShowPolygonsLayerChanged(bool value)
    {
        if (_polygonsOverlay != null)
            _polygonsOverlay.IsVisible = value;
    }

    private async Task ShowAlert(string title, string message, string cancel)
    {
        var currentWindow = Application.Current?.Windows.FirstOrDefault();
        if (currentWindow?.Page != null)
        {
            await currentWindow.Page.DisplayAlertAsync(title, message, cancel);
        }
    }
}