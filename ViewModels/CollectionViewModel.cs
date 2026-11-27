using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using CommunityToolkit.Mvvm.Messaging;
using GeologyMappingLite.Messages;
using GeologyMappingLite.Models;
using GeologyMappingLite.Services;

namespace GeologyMappingLite.ViewModels;

public partial class CollectionViewModel : ObservableObject
{
    private readonly DataService _dataService;
    private readonly SharedLocationService _sharedLocationService;
    private readonly LocationService _locationService;

    [ObservableProperty]
    private List<GeoPoint> _points = new();

    [ObservableProperty]
    private List<GeoRoute> _routes = new();

    [ObservableProperty]
    private List<GeoPolygon> _polygons = new();

    [ObservableProperty]
    private int _selectedPointTypeIndex = 0;

    [ObservableProperty]
    private string _pointName = string.Empty;

    [ObservableProperty]
    private string _pointStratum = string.Empty;

    [ObservableProperty]
    private string _pointLithology = string.Empty;

    [ObservableProperty]
    private string _pointStructure = string.Empty;

    [ObservableProperty]
    private string _pointNotes = string.Empty;

    [ObservableProperty]
    private GeoPoint? _selectedPoint;

    [ObservableProperty]
    private bool _isBusy;

    [ObservableProperty]
    private string _statusMessage = string.Empty;

    [ObservableProperty]
    private double _manualLatitude = 0;

    [ObservableProperty]
    private double _manualLongitude = 0;

    [ObservableProperty]
    private bool _useManualCoordinates = false;

    public List<string> PointTypeOptions { get; } = new() { "观察点", "构造点", "样品点", "照片点" };

    [ObservableProperty]
    private List<string> _selectedPointPhotos = new();

    public CollectionViewModel(DataService dataService, SharedLocationService sharedLocationService, LocationService locationService)
    {
        _dataService = dataService;
        _sharedLocationService = sharedLocationService;
        _locationService = locationService;
    }

    public async Task LoadDataAsync()
    {
        Points = await _dataService.LoadPointsAsync();
        Routes = await _dataService.LoadRoutesAsync();
        Polygons = await _dataService.LoadPolygonsAsync();
    }

    [RelayCommand]
    public async Task AddPointAsync()
    {
        if (IsBusy) return;
        IsBusy = true;

        try
        {
            double latitude = 0;
            double longitude = 0;
            double? elevation = null;
            double? accuracy = null;

            if (!UseManualCoordinates)
            {
                // 优先使用最新的GPS定位
                var position = await _locationService.GetCurrentLocationAsync();
                if (position != null)
                {
                    latitude = position.Latitude;
                    longitude = position.Longitude;
                    accuracy = position.Accuracy;
                    elevation = position.Altitude;
                    _sharedLocationService.Latitude = latitude;
                    _sharedLocationService.Longitude = longitude;
                    _sharedLocationService.Accuracy = accuracy;
                    StatusMessage = $"使用GPS定位: {latitude:F6}, {longitude:F6}";
                }
                else if (_sharedLocationService.HasLocation)
                {
                    // 回退到地图页面共享的位置
                    latitude = _sharedLocationService.Latitude;
                    longitude = _sharedLocationService.Longitude;
                    accuracy = _sharedLocationService.Accuracy;
                    StatusMessage = $"使用地图缓存定位: {latitude:F6}, {longitude:F6}";
                }
                else
                {
                    // 最终回退：提示用户手动输入或先在地图页面定位
                    StatusMessage = "⚠ 未获取到GPS定位，请先在地图页面点击[定位]按钮，或手动输入坐标";
                    latitude = 0;
                    longitude = 0;
                }
            }
            else
            {
                latitude = ManualLatitude;
                longitude = ManualLongitude;
                StatusMessage = "使用手动输入的坐标";
            }

            // 验证坐标有效性：拒绝(0,0)坐标
            if (Math.Abs(latitude) < 0.0001 && Math.Abs(longitude) < 0.0001)
            {
                await ShowAlert("坐标无效", "未能获取有效GPS坐标。请先在地图页面点击[定位]按钮获取位置，或手动输入坐标。", "确定");
                IsBusy = false;
                return;
            }

            var pointTypes = new[] { PointType.ObservationPoint, PointType.StructurePoint, PointType.SamplePoint, PointType.PhotoPoint };
            var pointType = pointTypes[SelectedPointTypeIndex];

            var pointNumber = await _dataService.GetNextPointNumberAsync();

            var point = new GeoPoint
            {
                Name = !string.IsNullOrWhiteSpace(PointName) ? PointName : $"观察点 {pointNumber}",
                PointType = pointType,
                Latitude = latitude,
                Longitude = longitude,
                Elevation = elevation,
                Accuracy = accuracy,
                PointNumber = pointNumber,
                Stratum = PointStratum,
                Lithology = PointLithology,
                Structure = PointStructure,
                Notes = PointNotes
            };

            await _dataService.AddPointAsync(point);
            await LoadDataAsync();
            ResetPointForm();
            StatusMessage = "地质点添加成功！";
            WeakReferenceMessenger.Default.Send(new DataChangedMessage("points"));
        }
        catch (Exception ex)
        {
            await ShowAlert("错误", $"添加失败: {ex.Message}", "确定");
        }
        finally
        {
            IsBusy = false;
        }
    }

    [RelayCommand]
    public async Task UpdatePointAsync()
    {
        if (SelectedPoint == null || IsBusy) return;
        IsBusy = true;

        try
        {
            var pointTypes = new[] { PointType.ObservationPoint, PointType.StructurePoint, PointType.SamplePoint, PointType.PhotoPoint };
            var pointType = pointTypes[SelectedPointTypeIndex];

            SelectedPoint.Name = PointName;
            SelectedPoint.PointType = pointType;
            SelectedPoint.Stratum = PointStratum;
            SelectedPoint.Lithology = PointLithology;
            SelectedPoint.Structure = PointStructure;
            SelectedPoint.Notes = PointNotes;

            if (UseManualCoordinates)
            {
                SelectedPoint.Latitude = ManualLatitude;
                SelectedPoint.Longitude = ManualLongitude;
            }

            await _dataService.UpdatePointAsync(SelectedPoint);
            await LoadDataAsync();
            ResetPointForm();
            StatusMessage = "地质点更新成功！";
            WeakReferenceMessenger.Default.Send(new DataChangedMessage("points"));
        }
        catch (Exception ex)
        {
            await ShowAlert("错误", $"更新失败: {ex.Message}", "确定");
        }
        finally
        {
            IsBusy = false;
        }
    }

    [RelayCommand]
    public async Task DeleteSelectedPointAsync()
    {
        if (SelectedPoint == null || IsBusy) return;

        var result = await ShowAlert("确认删除", 
            $"确定要删除地质点 \"{SelectedPoint.Name}\" 吗？", "删除", "取消");
        
        if (result)
        {
            IsBusy = true;
            try
            {
                await _dataService.DeletePointAsync(SelectedPoint.Id);
                await LoadDataAsync();
                ResetPointForm();
                StatusMessage = "地质点已删除";
                WeakReferenceMessenger.Default.Send(new DataChangedMessage("points"));
            }
            catch (Exception ex)
            {
                await ShowAlert("错误", $"删除失败: {ex.Message}", "确定");
            }
            finally
            {
                IsBusy = false;
            }
        }
    }

    [RelayCommand]
    public async Task DeletePointAsync(GeoPoint point)
    {
        if (point == null || IsBusy) return;

        var result = await ShowAlert("确认删除", 
            $"确定要删除地质点 \"{point.Name}\" 吗？", "删除", "取消");
        
        if (result)
        {
            IsBusy = true;
            try
            {
                await _dataService.DeletePointAsync(point.Id);
                await LoadDataAsync();
                
                if (SelectedPoint?.Id == point.Id)
                {
                    ResetPointForm();
                }
                
                StatusMessage = "地质点已删除";
                WeakReferenceMessenger.Default.Send(new DataChangedMessage("points"));
            }
            catch (Exception ex)
            {
                await ShowAlert("错误", $"删除失败: {ex.Message}", "确定");
            }
            finally
            {
                IsBusy = false;
            }
        }
    }

    public async Task DeleteRouteAsync(GeoRoute route)
    {
        if (route == null || IsBusy) return;

        var result = await ShowAlert("确认删除", 
            $"确定要删除路线 \"{route.Name}\" 吗？", "删除", "取消");
        
        if (result)
        {
            IsBusy = true;
            try
            {
                await _dataService.DeleteRouteAsync(route.Id);
                await LoadDataAsync();
                StatusMessage = "路线已删除";
                WeakReferenceMessenger.Default.Send(new DataChangedMessage("routes"));
            }
            catch (Exception ex)
            {
                await ShowAlert("错误", $"删除失败: {ex.Message}", "确定");
            }
            finally
            {
                IsBusy = false;
            }
        }
    }

    [RelayCommand]
    public async Task NavigateToPointAsync(GeoPoint point)
    {
        if (point == null) return;

        WeakReferenceMessenger.Default.Send(new NavigateToPointMessage(
            new NavigateToPointMessage.NavigateTarget
            {
                Latitude = point.Latitude,
                Longitude = point.Longitude,
                PointName = point.Name,
                Scale = 5000
            }));

        // 切换到地图 Tab
        await Shell.Current.GoToAsync("//MapPage");
    }

    [RelayCommand]
    public void SelectPoint(GeoPoint point)
    {
        SelectedPoint = point;
        PointName = point.Name;
        ManualLatitude = point.Latitude;
        ManualLongitude = point.Longitude;
        
        var typeIndex = (int)point.PointType;
        if (typeIndex >= 0 && typeIndex < PointTypeOptions.Count)
        {
            SelectedPointTypeIndex = typeIndex;
        }
        
        PointStratum = point.Stratum;
        PointLithology = point.Lithology;
        PointStructure = point.Structure;
        PointNotes = point.Notes;
    }

    partial void OnSelectedPointChanged(GeoPoint? value)
    {
        foreach (var point in Points)
        {
            point.IsSelected = (value != null && point.Id == value.Id);
        }
        
        if (value != null)
        {
            PointName = value.Name;
            PointStratum = value.Stratum;
            PointLithology = value.Lithology;
            PointStructure = value.Structure;
            PointNotes = value.Notes;
            
            var pointTypes = new[] { PointType.ObservationPoint, PointType.StructurePoint, PointType.SamplePoint, PointType.PhotoPoint };
            var typeIndex = Array.IndexOf(pointTypes, value.PointType);
            SelectedPointTypeIndex = typeIndex >= 0 ? typeIndex : 0;
            
            ManualLatitude = value.Latitude;
            ManualLongitude = value.Longitude;
            UseManualCoordinates = false;
            
            LoadSelectedPointPhotos();
        }
        else
        {
            ResetPointForm();
            SelectedPointPhotos = new List<string>();
        }
    }

    private void ResetPointForm()
    {
        foreach (var point in Points)
        {
            point.IsSelected = false;
        }
        PointName = string.Empty;
        SelectedPointTypeIndex = 0;
        PointStratum = string.Empty;
        PointLithology = string.Empty;
        PointStructure = string.Empty;
        PointNotes = string.Empty;
        ManualLatitude = 0;
        ManualLongitude = 0;
        UseManualCoordinates = false;
    }

    [RelayCommand]
    public async Task ExportDataAsync()
    {
        if (IsBusy) return;
        IsBusy = true;
        StatusMessage = "正在导出数据...";

        try
        {
            var filePath = await _dataService.ExportDataAsync();
            await ShowAlert("导出成功", $"数据已导出到:\n{filePath}", "确定");
            StatusMessage = "导出成功";
        }
        catch (Exception ex)
        {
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
                PickerTitle = "选择要导入的JSON文件"
            });

            if (result != null)
            {
                StatusMessage = "正在导入数据...";
                var success = await _dataService.ImportDataAsync(result.FullPath);
                if (success)
                {
                    await LoadDataAsync();
                    await ShowAlert("导入成功", "数据已成功导入", "确定");
                    StatusMessage = "导入成功";
                    WeakReferenceMessenger.Default.Send(new DataChangedMessage("import"));
                }
                else
                {
                    await ShowAlert("导入失败", "无法导入文件，请检查文件格式", "确定");
                }
            }
        }
        catch (Exception ex)
        {
            await ShowAlert("导入失败", $"错误: {ex.Message}", "确定");
        }
        finally
        {
            IsBusy = false;
        }
    }

    [RelayCommand]
    public async Task TakePhotoAsync()
    {
        if (IsBusy) return;
        IsBusy = true;

        try
        {
            var photoResult = await MediaPicker.CapturePhotoAsync();
            if (photoResult != null)
            {
                var photoDir = Path.Combine(_dataService.DataDirectory, "Photos");
                Directory.CreateDirectory(photoDir);

                var fileName = $"Photo_{DateTime.Now:yyyyMMdd_HHmmss}.jpg";
                var targetPath = Path.Combine(photoDir, fileName);

                using (var stream = await photoResult.OpenReadAsync())
                using (var fileStream = new FileStream(targetPath, FileMode.Create))
                {
                    await stream.CopyToAsync(fileStream);
                }

                if (SelectedPoint != null)
                {
                    SelectedPoint.PhotoPaths.Add(targetPath);
                    await _dataService.UpdatePointAsync(SelectedPoint);
                    StatusMessage = "照片已关联到当前地质点";
                }
                else
                {
                    double latitude = _sharedLocationService.HasLocation ? _sharedLocationService.Latitude : 0;
                    double longitude = _sharedLocationService.HasLocation ? _sharedLocationService.Longitude : 0;
                    double? accuracy = _sharedLocationService.HasLocation ? _sharedLocationService.Accuracy : null;
                    double? elevation = null;

                    // 尝试获取更新的GPS位置
                    var position = await _locationService.GetCurrentLocationAsync();
                    if (position != null)
                    {
                        latitude = position.Latitude;
                        longitude = position.Longitude;
                        accuracy = position.Accuracy;
                        elevation = position.Altitude;
                        _sharedLocationService.Latitude = latitude;
                        _sharedLocationService.Longitude = longitude;
                        _sharedLocationService.Accuracy = accuracy;
                    }

                    var pointNumber = await _dataService.GetNextPointNumberAsync();
                    var photoPoint = new GeoPoint
                    {
                        Name = $"照片点 {pointNumber}",
                        PointType = PointType.PhotoPoint,
                        Latitude = latitude,
                        Longitude = longitude,
                        Elevation = elevation,
                        Accuracy = accuracy,
                        PointNumber = pointNumber,
                        PhotoPaths = { targetPath }
                    };

                    await _dataService.AddPointAsync(photoPoint);
                    StatusMessage = "照片点已创建";
                    WeakReferenceMessenger.Default.Send(new DataChangedMessage("points"));
                }

                await LoadDataAsync();
                LoadSelectedPointPhotos();
            }
        }
        catch (Exception ex)
        {
            await ShowAlert("拍照失败", ex.Message, "确定");
        }
        finally
        {
            IsBusy = false;
        }
    }

    [RelayCommand]
    public async Task DeletePhotoAsync(string photoPath)
    {
        if (SelectedPoint == null || IsBusy) return;

        var result = await ShowAlert("确认删除", 
            "确定要删除这张照片吗？", "删除", "取消");
        
        if (result)
        {
            IsBusy = true;
            try
            {
                SelectedPoint.PhotoPaths.Remove(photoPath);
                await _dataService.UpdatePointAsync(SelectedPoint);
                
                if (File.Exists(photoPath))
                {
                    File.Delete(photoPath);
                }

                await LoadDataAsync();
                LoadSelectedPointPhotos();
                StatusMessage = "照片已删除";
            }
            catch (Exception ex)
            {
                await ShowAlert("删除失败", ex.Message, "确定");
            }
            finally
            {
                IsBusy = false;
            }
        }
    }

    [RelayCommand]
    public async Task SelectPhotoAsync(string photoPath)
    {
        try
        {
            await Launcher.OpenAsync(new OpenFileRequest
            {
                File = new ReadOnlyFile(photoPath)
            });
        }
        catch (Exception ex)
        {
            await ShowAlert("打开失败", ex.Message, "确定");
        }
    }

    private void LoadSelectedPointPhotos()
    {
        SelectedPointPhotos = SelectedPoint?.PhotoPaths ?? new List<string>();
    }

    private async Task ShowAlert(string title, string message, string cancel)
    {
        var currentWindow = Application.Current?.Windows.FirstOrDefault();
        if (currentWindow?.Page != null)
        {
            await currentWindow.Page.DisplayAlertAsync(title, message, cancel);
        }
    }

    private async Task<bool> ShowAlert(string title, string message, string accept, string cancel)
    {
        var currentWindow = Application.Current?.Windows.FirstOrDefault();
        if (currentWindow?.Page != null)
        {
            return await currentWindow.Page.DisplayAlertAsync(title, message, accept, cancel);
        }
        return false;
    }
}