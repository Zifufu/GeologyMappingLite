using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using CommunityToolkit.Mvvm.Messaging;
using GeologyMappingLite.Messages;
using GeologyMappingLite.Models;
using GeologyMappingLite.Services;

namespace GeologyMappingLite.ViewModels;

public partial class PolygonManageViewModel : ObservableObject
{
    private readonly DataService _dataService;
    private readonly LithologyColorService _lithologyColorService;

    [ObservableProperty]
    private List<PolygonItem> _polygons = new();

    [ObservableProperty]
    private int _totalPolygons;

    [ObservableProperty]
    private int _lithologyTypes;

    [ObservableProperty]
    private string _statusMessage = string.Empty;

    [ObservableProperty]
    private bool _isBusy;

    public PolygonManageViewModel(DataService dataService, LithologyColorService lithologyColorService)
    {
        _dataService = dataService;
        _lithologyColorService = lithologyColorService;
    }

    public async Task LoadPolygonsAsync()
    {
        if (IsBusy) return;
        IsBusy = true;

        try
        {
            var polygons = await _dataService.LoadPolygonsAsync();

            Polygons = polygons.Select(p => new PolygonItem
            {
                Polygon = p,
                DisplayColor = ParseColor(p.FillColor),
                OutlineColor = ParseOutlineColor(p.FillColor),
                VertexCount = p.Vertices.Count,
                CreatedAtStr = p.CreatedAt.ToString("yyyy-MM-dd HH:mm")
            }).OrderByDescending(p => p.Polygon.CreatedAt).ToList();

            TotalPolygons = polygons.Count;
            LithologyTypes = polygons
                .Where(p => !string.IsNullOrWhiteSpace(p.Lithology))
                .Select(p => p.Lithology.Trim())
                .Distinct(StringComparer.OrdinalIgnoreCase)
                .Count();

            StatusMessage = TotalPolygons > 0
                ? $"共 {TotalPolygons} 个多边形，{LithologyTypes} 种岩性"
                : "暂无多边形数据，请先在地图页面绘制";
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

    [RelayCommand]
    private async Task RenamePolygonAsync(PolygonItem item)
    {
        var currentWindow = Application.Current?.Windows.FirstOrDefault();
        if (currentWindow?.Page == null) return;

        var newName = await currentWindow.Page.DisplayPromptAsync(
            "重命名多边形",
            $"当前名称: {item.Polygon.Name}",
            "确定", "取消",
            initialValue: item.Polygon.Name);

        if (string.IsNullOrWhiteSpace(newName) || newName == item.Polygon.Name)
            return;

        item.Polygon.Name = newName.Trim();
        await _dataService.UpdatePolygonAsync(item.Polygon);
        await LoadPolygonsAsync();

        WeakReferenceMessenger.Default.Send(new DataChangedMessage("polygons"));
        StatusMessage = $"已重命名为 \"{newName.Trim()}\"";
    }

    [RelayCommand]
    private async Task ChangeColorAsync(PolygonItem item)
    {
        var currentWindow = Application.Current?.Windows.FirstOrDefault();
        if (currentWindow?.Page == null) return;

        var newColor = await currentWindow.Page.DisplayPromptAsync(
            "修改填充颜色",
            $"多边形: {item.Polygon.Name}\n当前颜色: {item.Polygon.FillColor}\n请输入 ARGB 颜色值（如 #80FF0000）：",
            "确定", "取消",
            initialValue: item.Polygon.FillColor);

        if (string.IsNullOrWhiteSpace(newColor) || newColor == item.Polygon.FillColor)
            return;

        // 验证颜色格式
        try
        {
            var c = Color.FromArgb(newColor.Trim());
            item.Polygon.FillColor = newColor.Trim();
            await _dataService.UpdatePolygonAsync(item.Polygon);
            await LoadPolygonsAsync();

            WeakReferenceMessenger.Default.Send(new DataChangedMessage("polygons"));
            StatusMessage = $"颜色已更新";
        }
        catch
        {
            await currentWindow.Page.DisplayAlertAsync("格式错误", "颜色格式无效，请输入 #AARRGGBB 格式", "确定");
        }
    }

    [RelayCommand]
    private async Task DeletePolygonAsync(PolygonItem item)
    {
        var currentWindow = Application.Current?.Windows.FirstOrDefault();
        if (currentWindow?.Page == null) return;

        var confirmed = await currentWindow.Page.DisplayAlertAsync(
            "确认删除",
            $"确定要删除多边形 \"{item.Polygon.Name}\" 吗？\n此操作不可撤销。",
            "删除", "取消");

        if (!confirmed) return;

        await _dataService.DeletePolygonAsync(item.Polygon.Id);
        await LoadPolygonsAsync();

        WeakReferenceMessenger.Default.Send(new DataChangedMessage("polygons"));
        StatusMessage = $"已删除 \"{item.Polygon.Name}\"";
    }

    [RelayCommand]
    private async Task NavigateToPolygonAsync(PolygonItem item)
    {
        // 计算多边形中心
        if (item.Polygon.Vertices.Count == 0) return;

        var centerLat = item.Polygon.Vertices.Average(v => v.Latitude);
        var centerLon = item.Polygon.Vertices.Average(v => v.Longitude);

        // 发送导航消息
        WeakReferenceMessenger.Default.Send(new NavigateToPointMessage(
            new NavigateToPointMessage.NavigateTarget
            {
                Latitude = centerLat,
                Longitude = centerLon,
                PointName = item.Polygon.Name,
                Scale = GetScaleForPolygon(item.Polygon),
                SwitchTab = true
            }));

        StatusMessage = $"正在导航到 \"{item.Polygon.Name}\"...";
    }

    private static double GetScaleForPolygon(GeoPolygon polygon)
    {
        if (polygon.Vertices.Count < 2) return 5000;
        var lats = polygon.Vertices.Select(v => v.Latitude);
        var lons = polygon.Vertices.Select(v => v.Longitude);
        var latSpan = lats.Max() - lats.Min();
        var lonSpan = lons.Max() - lons.Min();
        var maxSpan = Math.Max(latSpan, lonSpan);
        // 转换为近似米，再乘以2倍边距
        return Math.Max(maxSpan * 111320 * 2, 2000);
    }

    /// <summary>
    /// 数据导出（方便从管理页一键操作）
    /// </summary>
    [RelayCommand]
    private async Task ExportDataAsync()
    {
        if (IsBusy) return;
        IsBusy = true;
        StatusMessage = "正在导出...";

        try
        {
            var path = await _dataService.ExportDataAsync();
            StatusMessage = $"导出成功: {path}";

            var currentWindow = Application.Current?.Windows.FirstOrDefault();
            if (currentWindow?.Page != null)
                await currentWindow.Page.DisplayAlertAsync("导出成功", DataService.GetExportSuccessMessage(path), "确定");
        }
        catch (Exception ex)
        {
            StatusMessage = $"导出失败: {ex.Message}";
        }
        finally
        {
            IsBusy = false;
        }
    }

    /// <summary>
    /// 数据导入
    /// </summary>
    [RelayCommand]
    private async Task ImportDataAsync()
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
                StatusMessage = "正在导入...";
                var success = await _dataService.ImportDataAsync(result.FullPath);
                if (success)
                {
                    await LoadPolygonsAsync();
                    WeakReferenceMessenger.Default.Send(new DataChangedMessage("import"));
                    StatusMessage = "导入成功！";
                }
                else
                {
                    StatusMessage = "导入失败：文件格式不正确";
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
        }
        finally
        {
            IsBusy = false;
        }
    }

    private static Color ParseColor(string fillColor)
    {
        try { return Color.FromArgb(fillColor); }
        catch { return Colors.Gray; }
    }

    private static Color ParseOutlineColor(string fillColor)
    {
        try
        {
            if (fillColor.Length == 9 && fillColor.StartsWith("#"))
                return Color.FromArgb("#FF" + fillColor[3..]);
            return Color.FromArgb(fillColor);
        }
        catch { return Colors.Black; }
    }
}

/// <summary>
/// 多边形列表项视图模型
/// </summary>
public class PolygonItem
{
    public required GeoPolygon Polygon { get; init; }
    public Color DisplayColor { get; set; } = Colors.Gray;
    public Color OutlineColor { get; set; } = Colors.Black;
    public int VertexCount { get; set; }
    public string CreatedAtStr { get; set; } = string.Empty;

    public string LithologyDisplay =>
        string.IsNullOrWhiteSpace(Polygon.Lithology) ? "未指定" : Polygon.Lithology;
}
