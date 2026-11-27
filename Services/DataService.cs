using GeologyMappingLite.Models;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace GeologyMappingLite.Services;

public class DataService
{
    private readonly string _dataDirectory;
    private readonly JsonSerializerOptions _jsonOptions;

    public DataService(string? dataDirectory = null)
    {
        _dataDirectory = dataDirectory ?? Path.Combine(FileSystem.AppDataDirectory, "GeologyMappingLite");
        _jsonOptions = new JsonSerializerOptions
        {
            WriteIndented = true,
            PropertyNameCaseInsensitive = true,
            Converters = { new JsonStringEnumConverter() }
        };

        Directory.CreateDirectory(_dataDirectory);
    }

    public string DataDirectory => _dataDirectory;

    public async Task<List<GeoPoint>> LoadPointsAsync()
    {
        var filePath = GetFilePath("points.json");
        return await LoadFromFileAsync<List<GeoPoint>>(filePath) ?? new List<GeoPoint>();
    }

    public async Task SavePointsAsync(List<GeoPoint> points)
    {
        var filePath = GetFilePath("points.json");
        await SaveToFileAsync(filePath, points);
    }

    public async Task<GeoPoint?> LoadPointAsync(string id)
    {
        var points = await LoadPointsAsync();
        return points.FirstOrDefault(p => p.Id == id);
    }

    public async Task AddPointAsync(GeoPoint point)
    {
        var points = await LoadPointsAsync();
        points.Add(point);
        await SavePointsAsync(points);
    }

    public async Task UpdatePointAsync(GeoPoint point)
    {
        var points = await LoadPointsAsync();
        var index = points.FindIndex(p => p.Id == point.Id);
        if (index >= 0)
        {
            point.UpdatedAt = DateTime.Now;
            points[index] = point;
            await SavePointsAsync(points);
        }
    }

    public async Task DeletePointAsync(string id)
    {
        var points = await LoadPointsAsync();
        points.RemoveAll(p => p.Id == id);
        await SavePointsAsync(points);
    }

    public async Task<List<GeoRoute>> LoadRoutesAsync()
    {
        var filePath = GetFilePath("routes.json");
        return await LoadFromFileAsync<List<GeoRoute>>(filePath) ?? new List<GeoRoute>();
    }

    public async Task SaveRoutesAsync(List<GeoRoute> routes)
    {
        var filePath = GetFilePath("routes.json");
        await SaveToFileAsync(filePath, routes);
    }

    public async Task AddRouteAsync(GeoRoute route)
    {
        var routes = await LoadRoutesAsync();
        routes.Add(route);
        await SaveRoutesAsync(routes);
    }

    public async Task UpdateRouteAsync(GeoRoute route)
    {
        var routes = await LoadRoutesAsync();
        var index = routes.FindIndex(r => r.Id == route.Id);
        if (index >= 0)
        {
            route.UpdatedAt = DateTime.Now;
            routes[index] = route;
            await SaveRoutesAsync(routes);
        }
    }

    public async Task DeleteRouteAsync(string id)
    {
        var routes = await LoadRoutesAsync();
        routes.RemoveAll(r => r.Id == id);
        await SaveRoutesAsync(routes);
    }

    public async Task<List<GeoPolygon>> LoadPolygonsAsync()
    {
        var filePath = GetFilePath("polygons.json");
        return await LoadFromFileAsync<List<GeoPolygon>>(filePath) ?? new List<GeoPolygon>();
    }

    public async Task SavePolygonsAsync(List<GeoPolygon> polygons)
    {
        var filePath = GetFilePath("polygons.json");
        await SaveToFileAsync(filePath, polygons);
    }

    public async Task AddPolygonAsync(GeoPolygon polygon)
    {
        var polygons = await LoadPolygonsAsync();
        polygons.Add(polygon);
        await SavePolygonsAsync(polygons);
    }

    public async Task UpdatePolygonAsync(GeoPolygon polygon)
    {
        var polygons = await LoadPolygonsAsync();
        var index = polygons.FindIndex(p => p.Id == polygon.Id);
        if (index >= 0)
        {
            polygon.UpdatedAt = DateTime.Now;
            polygons[index] = polygon;
            await SavePolygonsAsync(polygons);
        }
    }

    public async Task DeletePolygonAsync(string id)
    {
        var polygons = await LoadPolygonsAsync();
        polygons.RemoveAll(p => p.Id == id);
        await SavePolygonsAsync(polygons);
    }

    public async Task RenamePolygonAsync(string id, string newName)
    {
        var polygons = await LoadPolygonsAsync();
        var polygon = polygons.FirstOrDefault(p => p.Id == id);
        if (polygon != null)
        {
            polygon.Name = newName;
            polygon.UpdatedAt = DateTime.Now;
            await SavePolygonsAsync(polygons);
        }
    }

    public async Task<string> ExportDataAsync()
    {
        // Android: 使用外部存储的公共目录，用户可以用文件管理器找到
        // Windows: 使用 AppData 下的 Export 目录
        var exportDir = GetExportDirectory();
        Directory.CreateDirectory(exportDir);

        var exportData = new
        {
            Points = await LoadPointsAsync(),
            Routes = await LoadRoutesAsync(),
            Polygons = await LoadPolygonsAsync(),
            ExportTime = DateTime.Now
        };

        var filePath = Path.Combine(exportDir, $"GeologyData_{DateTime.Now:yyyyMMdd_HHmmss}.json");
        await SaveToFileAsync(filePath, exportData);
        return filePath;
    }

    /// <summary>
    /// 获取导出成功后的用户友好提示信息
    /// </summary>
    public static string GetExportSuccessMessage(string filePath)
    {
#if ANDROID
        var fileName = Path.GetFileName(filePath);
        return $"文件已导出！\n\n📁 查找方法：\n" +
               $"打开「文件管理器」→「内部存储」→\n" +
               $"Android → data → 找到本应用包名 →\n" +
               $"files → Export →\n" +
               $"{fileName}\n\n" +
               $"或通过 USB 连接电脑导出。";
#else
        return $"数据已导出到:\n{filePath}";
#endif
    }

    /// <summary>
    /// 获取导出目录。Android 上返回用户可访问的外部文件目录，
    /// Windows 上返回 AppData 下的 Export 目录。
    ///
    /// Android 路径: /storage/emulated/0/Android/data/&lt;包名&gt;/files/Export/
    /// （用户可通过"文件管理器 → 内部存储 → Android → data → &lt;包名&gt; → files → Export"找到）
    /// </summary>
    private static string GetExportDirectory()
    {
#if ANDROID
        // 应用外部文件目录：无需额外权限，用户可通过文件管理器访问
        try
        {
            var externalDir = Android.App.Application.Context.GetExternalFilesDir(null);
            if (externalDir != null && !string.IsNullOrEmpty(externalDir.AbsolutePath))
            {
                var dir = Path.Combine(externalDir.AbsolutePath, "Export");
                return dir;
            }
        }
        catch { }

        // 回退到应用私有目录
        return Path.Combine(FileSystem.AppDataDirectory, "Export");
#else
        return Path.Combine(FileSystem.AppDataDirectory, "Export");
#endif
    }

    public async Task<bool> ImportDataAsync(string filePath)
    {
        try
        {
            if (!File.Exists(filePath))
                return false;

            var json = await File.ReadAllTextAsync(filePath);
            var importData = JsonSerializer.Deserialize<ImportData>(json, _jsonOptions);

            if (importData == null)
                return false;

            if (importData.Points != null)
            {
                var points = await LoadPointsAsync();
                points.AddRange(importData.Points);
                await SavePointsAsync(points);
            }

            if (importData.Routes != null)
            {
                var routes = await LoadRoutesAsync();
                routes.AddRange(importData.Routes);
                await SaveRoutesAsync(routes);
            }

            if (importData.Polygons != null)
            {
                var polygons = await LoadPolygonsAsync();
                polygons.AddRange(importData.Polygons);
                await SavePolygonsAsync(polygons);
            }

            return true;
        }
        catch
        {
            return false;
        }
    }

    public async Task<int> GetNextPointNumberAsync()
    {
        var points = await LoadPointsAsync();
        return points.Any() ? points.Max(p => p.PointNumber) + 1 : 1;
    }

    public async Task<int> GetNextRouteNumberAsync()
    {
        var routes = await LoadRoutesAsync();
        return routes.Any() ? routes.Max(r => r.RouteNumber) + 1 : 1;
    }

    private string GetFilePath(string fileName)
    {
        return Path.Combine(_dataDirectory, fileName);
    }

    private async Task<T?> LoadFromFileAsync<T>(string filePath)
    {
        try
        {
            if (!File.Exists(filePath))
                return default;

            var json = await File.ReadAllTextAsync(filePath);
            return JsonSerializer.Deserialize<T>(json, _jsonOptions);
        }
        catch (Exception ex)
        {
            System.Diagnostics.Debug.WriteLine($"[DataService] 加载文件失败 {filePath}: {ex.Message}");
            return default;
        }
    }

    private async Task SaveToFileAsync<T>(string filePath, T data)
    {
        try
        {
            var json = JsonSerializer.Serialize(data, _jsonOptions);
            // 原子写入：先写临时文件，再替换目标文件
            var tempPath = filePath + ".tmp";
            await File.WriteAllTextAsync(tempPath, json);
            if (File.Exists(filePath))
                File.Delete(filePath);
            File.Move(tempPath, filePath);
        }
        catch (Exception ex)
        {
            System.Diagnostics.Debug.WriteLine($"[DataService] 保存文件失败 {filePath}: {ex.Message}");
            throw; // 重新抛出异常，让调用方知道保存失败
        }
    }

    private class ImportData
    {
        public List<GeoPoint>? Points { get; set; }
        public List<GeoRoute>? Routes { get; set; }
        public List<GeoPolygon>? Polygons { get; set; }
    }
}