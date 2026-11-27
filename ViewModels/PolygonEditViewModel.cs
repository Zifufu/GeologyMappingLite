using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using CommunityToolkit.Mvvm.Messaging;
using GeologyMappingLite.Messages;
using GeologyMappingLite.Services;

namespace GeologyMappingLite.ViewModels;

public partial class PolygonEditViewModel : ObservableObject
{
    private readonly LithologyColorService _lithologyColorService;

    [ObservableProperty]
    private string _polygonName = string.Empty;

    [ObservableProperty]
    private string _lithology = string.Empty;

    [ObservableProperty]
    private string _formation = string.Empty;

    [ObservableProperty]
    private string _fillColor = "#80FF6B6B";

    [ObservableProperty]
    private string _hexColorInput = "#80FF6B6B";

    [ObservableProperty]
    private Color _previewColor = Color.FromArgb("#80FF6B6B");

    [ObservableProperty]
    private int _vertexCount;

    [ObservableProperty]
    private string _statusMessage = string.Empty;

    /// <summary>
    /// 预设地质标准色（16种）
    /// </summary>
    public List<ColorPaletteItem> PaletteColors { get; } = new()
    {
        new("#80FF6B6B", "花岗岩红"), new("#80F4E860", "砂岩黄"), new("#8087CEEB", "灰岩蓝"),
        new("#809ACD32", "页岩绿"), new("#80DDA0DD", "闪长紫"), new("#80BDB76B", "泥岩橄榄"),
        new("#80DEB887", "砾岩棕"), new("#80F08080", "片麻浅红"), new("#808FBC8F", "片岩灰绿"),
        new("#80708090", "板岩蓝灰"), new("#80FF69B4", "正长粉"), new("#8040E0D0", "橄榄青绿"),
        new("#80696969", "玄武暗灰"), new("#80E6E6FA", "大理淡紫"), new("#80F0E68C", "冲积浅黄"),
        new("#80C0C0C0", "通用灰"),
    };

    [ObservableProperty]
    private ColorPaletteItem? _selectedPaletteItem;

    public PolygonEditViewModel(LithologyColorService lithologyColorService)
    {
        _lithologyColorService = lithologyColorService;
    }

    /// <summary>
    /// 初始化：从上一页传来的预填信息
    /// </summary>
    public void Initialize(int vertexCount, string? defaultLithology = null)
    {
        VertexCount = vertexCount;
        if (!string.IsNullOrWhiteSpace(defaultLithology))
        {
            Lithology = defaultLithology;
        }

        // 根据岩性获取默认颜色
        var defaultColor = _lithologyColorService.GetFillColor(defaultLithology ?? "未知");
        FillColor = defaultColor;
        HexColorInput = defaultColor;
        UpdatePreview();

        // 默认名称
        PolygonName = string.IsNullOrWhiteSpace(defaultLithology) ? "未命名多边形" : defaultLithology;

        // 选中对应调色板颜色
        SelectedPaletteItem = PaletteColors.FirstOrDefault(p => p.ColorCode == defaultColor);
    }

    partial void OnHexColorInputChanged(string value)
    {
        try
        {
            if (value.StartsWith("#") && (value.Length == 7 || value.Length == 9))
            {
                PreviewColor = Color.FromArgb(value);
                FillColor = value;
                StatusMessage = string.Empty;
            }
        }
        catch
        {
            StatusMessage = "颜色格式无效，请输入 #AARRGGBB 或 #RRGGBB";
        }
    }

    partial void OnSelectedPaletteItemChanged(ColorPaletteItem? value)
    {
        if (value != null)
        {
            FillColor = value.ColorCode;
            HexColorInput = value.ColorCode;
            UpdatePreview();
        }
    }

    [RelayCommand]
    private void SelectPaletteColor(ColorPaletteItem item)
    {
        SelectedPaletteItem = item;
    }

    [RelayCommand]
    private async Task SaveAsync()
    {
        if (string.IsNullOrWhiteSpace(PolygonName))
        {
            StatusMessage = "请输入多边形名称";
            return;
        }

        var result = new PolygonEditResult
        {
            Name = PolygonName.Trim(),
            Lithology = Lithology?.Trim() ?? string.Empty,
            Formation = Formation?.Trim() ?? string.Empty,
            FillColor = FillColor,
            IsCancelled = false
        };

        WeakReferenceMessenger.Default.Send(new PolygonEditCompletedMessage(result));
        await Shell.Current.GoToAsync("..");
    }

    [RelayCommand]
    private async Task CancelAsync()
    {
        var result = new PolygonEditResult { IsCancelled = true };
        WeakReferenceMessenger.Default.Send(new PolygonEditCompletedMessage(result));
        await Shell.Current.GoToAsync("..");
    }

    private void UpdatePreview()
    {
        try
        {
            PreviewColor = Color.FromArgb(FillColor);
        }
        catch
        {
            PreviewColor = Color.FromArgb("#80C0C0C0");
        }
    }
}

public class ColorPaletteItem
{
    public string ColorCode { get; }
    public string Label { get; }

    public ColorPaletteItem(string colorCode, string label)
    {
        ColorCode = colorCode;
        Label = label;
    }

    public Color DisplayColor
    {
        get
        {
            try { return Color.FromArgb(ColorCode); }
            catch { return Colors.Gray; }
        }
    }

    public Color OutlineColor
    {
        get
        {
            try
            {
                // 把半透明的变为不透明的边框
                if (ColorCode.Length == 9 && ColorCode.StartsWith("#"))
                    return Color.FromArgb("#FF" + ColorCode[3..]);
                return Color.FromArgb(ColorCode);
            }
            catch { return Colors.Black; }
        }
    }
}
