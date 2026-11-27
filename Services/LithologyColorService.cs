namespace GeologyMappingLite.Services;

/// <summary>
/// 岩性→颜色映射服务。内置常见岩性颜色对照表，支持自定义。
/// 颜色格式为 ARGB 十六进制（如 "#80FF0000" = 半透明红）。
/// </summary>
public class LithologyColorService
{
    /// <summary>
    /// 默认岩性颜色对照表
    /// </summary>
    private static readonly Dictionary<string, string> DefaultColors = new(StringComparer.OrdinalIgnoreCase)
    {
        // 岩浆岩
        ["花岗岩"] = "#80FF6B6B",   // 半透明红
        ["流纹岩"] = "#80FF8C69",   // 半透明橙红
        ["闪长岩"] = "#80DDA0DD",   // 半透明紫
        ["安山岩"] = "#8098D8C8",   // 半透明绿灰
        ["辉长岩"] = "#80808080",   // 半透明深灰
        ["玄武岩"] = "#80696969",   // 半透明暗灰
        ["橄榄岩"] = "#8040E0D0",   // 半透明青绿
        ["正长岩"] = "#80FF69B4",   // 半透明粉红

        // 沉积岩
        ["砂岩"] = "#80F4E860",     // 半透明黄
        ["页岩"] = "#809ACD32",     // 半透明黄绿
        ["灰岩"] = "#8087CEEB",     // 半透明天蓝
        ["白云岩"] = "#80B0E0E6",   // 半透明浅蓝
        ["泥岩"] = "#80BDB76B",     // 半透明橄榄
        ["砾岩"] = "#80DEB887",     // 半透明棕
        ["角砾岩"] = "#80D2B48C",   // 半透明浅棕
        ["硅质岩"] = "#80FFF8DC",   // 半透明米白
        ["煤"] = "#80333333",       // 半透明黑灰

        // 变质岩
        ["片麻岩"] = "#80F08080",   // 半透明浅红
        ["片岩"] = "#808FBC8F",     // 半透明灰绿
        ["板岩"] = "#80708090",     // 半透明蓝灰
        ["千枚岩"] = "#80A9A9A9",   // 半透明银灰
        ["大理岩"] = "#80E6E6FA",   // 半透明淡紫白
        ["石英岩"] = "#80F5DEB3",   // 半透明小麦色
        ["糜棱岩"] = "#808B8378",   // 半透明灰褐

        // 第四系 / 松散堆积
        ["冲积物"] = "#80F0E68C",   // 半透明浅黄
        ["坡积物"] = "#80EEDD82",   // 半透明金色
        ["残积物"] = "#80DAA520",   // 半透明暗黄
        ["冰川堆积"] = "#80B0E2FF", // 半透明浅青

        // 通用
        ["未知"] = "#80C0C0C0",     // 半透明灰
    };

    /// <summary>
    /// 自定义覆盖的颜色映射
    /// </summary>
    private readonly Dictionary<string, string> _customColors = new(StringComparer.OrdinalIgnoreCase);

    /// <summary>
    /// 根据岩性名称获取填充色
    /// </summary>
    public string GetFillColor(string lithology)
    {
        if (string.IsNullOrWhiteSpace(lithology))
            return "#80C0C0C0"; // 默认灰色

        // 先查自定义映射
        if (_customColors.TryGetValue(lithology, out var custom))
            return custom;

        // 再查默认映射（子串匹配也支持）
        if (DefaultColors.TryGetValue(lithology, out var color))
            return color;

        // 子串模糊匹配
        foreach (var kv in DefaultColors)
        {
            if (lithology.Contains(kv.Key, StringComparison.OrdinalIgnoreCase))
                return kv.Value;
        }

        // 无匹配，生成一个基于名称的稳定颜色
        return GenerateStableColor(lithology);
    }

    /// <summary>
    /// 设置自定义颜色映射
    /// </summary>
    public void SetCustomColor(string lithology, string fillColor)
    {
        _customColors[lithology] = fillColor;
    }

    /// <summary>
    /// 获取所有已知的颜色映射（默认 + 自定义，自定义覆盖默认）
    /// </summary>
    public Dictionary<string, string> GetAllMappings()
    {
        var all = new Dictionary<string, string>(DefaultColors, StringComparer.OrdinalIgnoreCase);
        foreach (var kv in _customColors)
            all[kv.Key] = kv.Value;
        return all;
    }

    /// <summary>
    /// 基于名称哈希生成一个稳定的半透明颜色
    /// </summary>
    private static string GenerateStableColor(string lithology)
    {
        var hash = lithology.GetHashCode();
        var r = (byte)((hash >> 16) & 0xFF);
        var g = (byte)((hash >> 8) & 0xFF);
        var b = (byte)(hash & 0xFF);
        // 半透明 (alpha ~128)
        return $"#80{r:X2}{g:X2}{b:X2}";
    }
}
