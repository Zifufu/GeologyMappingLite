using CommunityToolkit.Mvvm.ComponentModel;
using GeologyMappingLite.Models;
using GeologyMappingLite.Services;

namespace GeologyMappingLite.ViewModels;

public partial class LegendViewModel : ObservableObject
{
    private readonly DataService _dataService;
    private readonly LithologyColorService _lithologyColorService;

    [ObservableProperty]
    private List<LegendEntry> _legendEntries = new();

    [ObservableProperty]
    private string _statusMessage = string.Empty;

    [ObservableProperty]
    private bool _isBusy;

    public LegendViewModel(DataService dataService, LithologyColorService lithologyColorService)
    {
        _dataService = dataService;
        _lithologyColorService = lithologyColorService;
    }

    public async Task LoadLegendAsync()
    {
        if (IsBusy) return;
        IsBusy = true;

        try
        {
            var polygons = await _dataService.LoadPolygonsAsync();

            // 按岩性分组，去重
            var entries = new Dictionary<string, LegendEntry>(StringComparer.OrdinalIgnoreCase);

            foreach (var polygon in polygons)
            {
                var key = !string.IsNullOrWhiteSpace(polygon.Lithology)
                    ? polygon.Lithology
                    : "未分类";

                if (!entries.ContainsKey(key))
                {
                    var fillColor = _lithologyColorService.GetFillColor(polygon.Lithology);
                    entries[key] = new LegendEntry
                    {
                        Lithology = polygon.Lithology,
                        Formation = polygon.Formation,
                        FillColor = fillColor,
                        PolygonCount = 1
                    };
                }
                else
                {
                    entries[key].PolygonCount++;
                }
            }

            LegendEntries = entries.Values.OrderBy(e => e.Lithology).ToList();
            StatusMessage = LegendEntries.Count > 0
                ? $"共 {LegendEntries.Count} 种岩性单元"
                : "暂无地质多边形数据，请先在地图页面绘制";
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
}

public class LegendEntry
{
    public string Lithology { get; set; } = string.Empty;
    public string Formation { get; set; } = string.Empty;
    public string FillColor { get; set; } = "#80C0C0C0";
    public int PolygonCount { get; set; }

    /// <summary>
    /// 显示名称（岩性 + 地层）
    /// </summary>
    public string DisplayName =>
        string.IsNullOrWhiteSpace(Formation)
            ? (string.IsNullOrWhiteSpace(Lithology) ? "未分类" : Lithology)
            : $"{Lithology} ({Formation})";

    /// <summary>
    /// 边线色（填充色+不透明）
    /// </summary>
    public string OutlineColor
    {
        get
        {
            if (FillColor.Length >= 9 && FillColor.StartsWith("#"))
                return "#FF" + FillColor[3..];
            return "#FF333333";
        }
    }
}
