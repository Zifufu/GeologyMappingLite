# GeologyMappingLite（简易地质填图系统）

基于 **ArcGIS Maps SDK for .NET Project Templates** 模板创建，使用 .NET MAUI + ArcGIS Maps SDK for .NET 开发的跨平台地质填图应用，支持 Windows 桌面端和 Android 移动端。

## 功能特性

### 🗺️ 地图页面
- **地图显示**：默认影像底图，支持缩放/平移操作
- **底图切换**：支持影像、街道、地形、灰度四种底图样式
- **GPS定位**：点击定位按钮获取当前位置，显示经纬度和精度
- **图层控制**：地质点、路线、多边形图层的显示/隐藏切换
- **轨迹记录**：开始/停止轨迹记录功能
- **测试路线**：桌面端一键生成演示路线（6个点的环形路线）
- **多边形绘制**：点击地图添加顶点绘制地质区域多边形
- **自定义属性编辑**：绘制完成后进入属性编辑页，支持自定义命名、岩性、地层和自由选择填充颜色

### 📋 采集页面
- **地质点管理**：添加、编辑、删除地质点
- **坐标输入**：支持自动定位和手动输入坐标两种方式
- **点类型**：观察点、构造点、样品点、照片点
- **照片关联**：为地质点拍照并保存关联照片
- **数据导入导出**：支持 JSON 格式的数据导入导出

### 📐 管理页面
- **多边形列表**：展示所有多边形，含名称、岩性、颜色色块、顶点数
- **编辑操作**：重命名多边形、修改填充颜色
- **删除操作**：确认后删除多边形（数据同步到地图和其他页面）
- **缩放到多边形**：一键跳转到地图页并缩放到多边形位置
- **数据导入导出**：支持 JSON 格式数据的导入/导出

### 📊 统计页面
- **聚合统计**：地质点/路线/多边形总数，点类型分布，路线总长
- **元素详细列表**：列出所有地质点、路线、多边形（含经纬度、航点数、颜色块）
- **缩放到元素**：点击任意元素的 🔍 按钮自动跳转到地图页并缩放到该位置
- **类型筛选**：支持按"全部/地质点/路线/多边形"筛选列表显示
- **数据管理**：一键导出、导入、清除全部数据

### 💾 数据同步
- 实时数据同步：添加/删除/导入数据后自动刷新地图显示
- 使用 WeakReferenceMessenger 实现跨页面数据通知

## 技术栈

| 技术 | 版本 |
|------|------|
| .NET MAUI | 10.0 |
| ArcGIS Maps SDK for .NET | 200.4.0 |
| CommunityToolkit.Mvvm | 8.3.2 |
| Visual Studio | 2026 |

## 环境搭建

### 前置条件

1. 安装 [Visual Studio 2026](https://visualstudio.microsoft.com/)
2. 安装 **.NET MAUI 开发工作负载**（包含 Android SDK）
3. 安装 **ArcGIS Maps SDK for .NET Project Templates** 扩展（Visual Studio Marketplace）
4. 获取 ArcGIS API Key（[申请地址](https://developers.arcgis.com/dashboard/)）

### 项目创建

本项目使用 **ArcGIS Maps SDK for .NET Project Templates** 扩展创建：

1. 打开 Visual Studio → 创建新项目
2. 搜索 **ArcGIS Maps SDK for .NET (MAUI)** 模板
3. 选择模板并配置项目名称和位置
4. 项目自动包含 ArcGIS Runtime 初始化、地图组件和必要依赖

### 开发环境配置

```bash
# 克隆项目
git clone <repository-url>
cd GeologyMappingLite

# 还原依赖
dotnet restore
```

### API Key 配置

API Key 已配置在 [MauiProgram.cs](file:///C:/Users/28758/Documents/trae_projects/geosystem/GeologyMappingLite/MauiProgram.cs) 中：

```csharp
.UseArcGISRuntime(config =>
{
    config.UseApiKey("AAPTahvJHgVmseTnnotiEJ1qa1A...");
})
```

## 运行项目

### Windows 桌面端

```bash
dotnet run -f net10.0-windows10.0.19041.0
```

或在 Visual Studio 中选择 `Windows Machine` 目标运行。

### Android 模拟器

```bash
dotnet run -f net10.0-android
```

或在 Visual Studio 中选择 Android 模拟器目标运行。

### Android 真机

1. 启用手机 USB 调试模式
2. 通过 USB 连接手机
3. 在 Visual Studio 中选择连接的设备运行

## 项目结构

```
GeologyMappingLite/
├── Models/                    # 数据模型
│   ├── GeoFeature.cs          # 地理要素基类
│   ├── GeoPoint.cs            # 地质点模型
│   ├── GeoRoute.cs            # 路线模型
│   └── GeoPolygon.cs          # 多边形模型
├── ViewModels/                # 视图模型
│   ├── MapViewModel.cs        # 地图页面逻辑
│   ├── CollectionViewModel.cs # 采集页面逻辑
│   ├── PolygonEditViewModel.cs # 多边形属性编辑逻辑
│   ├── PolygonManageViewModel.cs # 多边形管理逻辑
│   ├── StatisticsViewModel.cs # 统计分析逻辑
│   └── LegendViewModel.cs     # 图例逻辑
├── Views/                     # 视图页面
│   ├── MapPage.xaml/.cs       # 地图页面
│   ├── CollectionPage.xaml/.cs # 采集页面
│   ├── PolygonEditPage.xaml/.cs # 多边形属性编辑页
│   ├── PolygonManagePage.xaml/.cs # 多边形管理页
│   ├── StatisticsPage.xaml/.cs # 统计分析页
│   └── LegendPage.xaml/.cs    # 图例页
├── Services/                  # 服务层
│   ├── ArcGISService.cs       # ArcGIS 地图服务
│   ├── DataService.cs         # JSON 数据持久化
│   ├── LocationService.cs     # GPS 定位服务
│   └── SharedLocationService.cs # 共享位置服务
├── Converters/                # 数据转换器
│   ├── BoolToColorConverter.cs
│   ├── BoolNegationConverter.cs
│   ├── BoolToBackgroundColorConverter.cs
│   ├── NullToBoolConverter.cs
│   └── ItemTappedEventArgsConverter.cs
├── Messages/                  # 消息传递
│   └── DataChangedMessage.cs  # 数据变更通知
├── Resources/                 # 资源文件
│   ├── Styles/                # 样式定义
│   ├── Images/                # 图片资源
│   └── Fonts/                 # 字体文件
├── Platforms/                 # 平台特定代码
│   ├── Android/               # Android 配置
│   └── Windows/               # Windows 配置
├── AppShell.xaml              # 导航结构
├── MauiProgram.cs             # 应用入口
└── GeologyMappingLite.csproj  # 项目配置
```

## 核心技术点

### 数据同步机制

使用 `WeakReferenceMessenger` 实现跨页面数据通信：

```csharp
// 注册消息监听
WeakReferenceMessenger.Default.Register<DataChangedMessage>(this, async (_, message) =>
{
    await RefreshDataAsync();
});

// 发送数据变更通知
WeakReferenceMessenger.Default.Send(new DataChangedMessage("points"));
```

### 图层可见性控制

通过 ID 查找 GraphicsOverlay，避免引用过时：

```csharp
var overlay = _mapView?.GraphicsOverlays.FirstOrDefault(o => o.Id == "Points");
if (overlay != null)
    overlay.IsVisible = value;
```

### GPS 定位超时

使用 `Task.WhenAny` 实现可靠的 8 秒超时：

```csharp
var locationTask = Geolocation.Default.GetLocationAsync(request);
var timeoutTask = Task.Delay(8000);
var completedTask = await Task.WhenAny(locationTask, timeoutTask);
```

## 打包发布

### Windows 打包

```bash
dotnet publish -f net10.0-windows10.0.19041.0 -c Release
```

输出目录：`bin\Release\net10.0-windows10.0.19041.0\win-x64\publish\`

### Android 打包

```bash
dotnet publish -f net10.0-android -c Release
```

输出目录：`bin\Release\net10.0-android\publish\`

#### 签名配置

项目已配置签名密钥，在 `GeologyMappingLite.csproj` 中：

```xml
<AndroidKeyStore>true</AndroidKeyStore>
<AndroidSigningKeyStore>C:\Users\<用户名>\AppData\Local\Xamarin\Mono for Android\debug.keystore</AndroidSigningKeyStore>
<AndroidSigningKeyAlias>zz</AndroidSigningKeyAlias>
<AndroidSigningStorePass>051014</AndroidSigningStorePass>
<AndroidSigningKeyPass>051014</AndroidSigningKeyPass>
```

> **注意**：当前使用调试密钥签名，发布到应用商店时需要使用正式发布密钥。

## 导入/导出测试指南

导入/导出功能支持在 Windows 桌面端和 Android 移动端之间迁移地质数据。

### 测试步骤

#### 1. 桌面端导出测试
1. 在地图页绘制若干地质点和多边形，添加测试路线
2. 切换到「管理」或「统计」页面，点击「📤 导出数据」
3. 导出成功后弹出对话框显示文件路径
4. 复制路径，在文件浏览器中打开导出的 JSON 文件
5. 验证 JSON 结构包含三部分：`Points`、`Routes`、`Polygons`，以及 `ExportTime` 字段

#### 2. 桌面端导入测试（往返测试）
1. 先**导出数据** → 记下导出文件路径
2. 点击「🗑️ 清除全部数据」 → 确认清除
3. 切换到地图页确认数据显示为空（仅底图可见）
4. 点击「📥 导入数据」 → 选择刚才的导出文件
5. 确认：地图页显示所有地质点、路线、多边形恢复
6. **关键验证**：切换 Tab（地图 → 采集 → 管理 → 返回地图），确认数据未丢失

#### 3. 跨平台测试（Android → 桌面端）
1. 在 Android 设备上打开 App，采集若干地质点和路线
2. 在「统计」页点击「导出数据」
3. 将导出的 JSON 文件通过 USB/蓝牙/云盘传输到 Windows 电脑
4. 在桌面端 App 的「管理」或「统计」页点击「导入数据」
5. 选择导入的 JSON 文件
6. 验证：地图页显示 Android 端采集的所有数据
7. 验证：切换 Tab 后数据不丢失

#### 4. 跨平台测试（桌面端 → Android）
1. 在桌面端绘制多边形、添加地质点
2. 导出 JSON
3. 传输到 Android 设备
4. 在 Android 端导入
5. 验证数据在地图上正确显示

#### 5. 边界情况测试

| 测试场景 | 预期结果 |
|----------|----------|
| 导出空数据（无任何点/路线/多边形） | 成功导出，JSON 中 Points/Routes/Polygons 均为空数组 |
| 导入格式错误的 JSON 文件 | 提示"导入失败：文件格式不正确" |
| 导入非 JSON 文件（.txt/.png） | 文件选择器限制为 .json，无法选中非 JSON 文件 |
| 导入只含 Points 的 JSON（无 Routes/Polygons） | 正常导入 Points，不影响已有 Routes 和 Polygons |
| 导入只含 Polygons 的 JSON | 正常导入 Polygons |
| 重复导入同一个文件 | 数据被追加（不会去重），地图上可能显示重复元素 |
| 快速连续点击导入按钮 | 不会触发多次导入（IsBusy 标志防抖） |
| 导出时磁盘空间不足 | 抛出异常，显示"导出失败" |

#### 6. 数据完整性验证
导出后检查 JSON 文件内容：
- `Points[].id`：GUID 格式的非空字符串
- `Points[].latitude/longitude`：有效经纬度范围
- `Points[].pointType`：枚举值（observationPoint/structurePoint/samplePoint/photoPoint）
- `Routes[].waypoints`：包含 latitude/longitude/timestamp
- `Polygons[].vertices`：至少 3 个点的坐标数组
- `Polygons[].fillColor`：#AARRGGBB 格式的十六进制颜色

### 数据目录

- **Windows 导出目录**：`C:\Users\<用户名>\AppData\Local\Packages\<包名>\LocalCache\Export\`
- **Android 导出目录**：`/data/data/<包名>/files/Export/`
- 导出文件名格式：`GeologyData_yyyyMMdd_HHmmss.json`

## 数据存储

数据以 JSON 格式存储在应用私有目录：

- **Windows**: `C:\Users\<用户名>\AppData\Local\Packages\<包名>\LocalCache\GeologyMappingLite\`
- **Android**: `/data/data/<包名>/files/GeologyMappingLite/`

文件结构：
- `points.json` - 地质点数据
- `routes.json` - 路线数据
- `polygons.json` - 多边形数据
- `Photos/` - 照片文件夹

## 已知问题与解决方案

| 问题 | 解决方案 |
|------|----------|
| GPS 定位卡死 | 使用 `Task.WhenAny` 实现 8 秒超时，超时后使用默认坐标（武汉） |
| 图层切换无效 | 通过 ID 查找正确的 GraphicsOverlay，避免引用过时 |
| 删除后地图残留 | 重新加载数据时使用正确的 overlay 清除图形 |
| Android 拍照权限 | 在 AndroidManifest.xml 中配置 CAMERA 权限 |
| Frame 已过时 (.NET 9+) | 替换为 Border 控件，设置 `StrokeShape="RoundRectangle 8"` |
| ListView 已过时 (.NET 9+) | 替换为 CollectionView，移除 ViewCell |
| DisplayAlert 已过时 | 使用 `Application.Current.Windows.FirstOrDefault()?.Page.DisplayAlertAsync` |
| Color.FromHex 已过时 | 实现 ParseColor 方法使用 Color.FromRgb |
| AndroidManifest.xml 编码错误 | 使用 UTF-8 无 BOM 格式保存 |
| Java 进程退出代码 2 | 清理构建缓存后重新构建 |
| ViewPager R.java 缺失 | 清理 NuGet 缓存并重新还原 |
| **Android 端地质点不显示** | (1) GraphicsOverlay 重复叠加导致渲染异常，添加 `_overlaysInitialized` 标志防止重复创建；(2) `App.Current.Handler.MauiContext` 在 Android 上可能为 null，改为构造函数注入 `LocationService`；(3) 坐标 (0,0) 时阻止添加并提示用户 |
| **Android 端采集点坐标不显示** | (1) 采集页面点列表增加经纬度显示（`lat:xx.xxxx lon:xx.xxxx`）；(2) 优化定位策略：优先获取最新 GPS → 回退共享位置 → 提示用户手动输入；(3) 添加坐标有效性验证 |
| **LocationService 使用静态访问器** | 改为构造函数注入 `DataService`，消除对 `App.DataService` 静态属性的依赖 |
| **GPS 定位优先使用缓存** | 改为优先使用最新 GPS 定位，缓存位置仅作为回退，避免 Android 上使用过期位置 |
| **地图重复定位** | 添加 `_hasAutoLocated` 标志，仅在首次定位时自动缩放到当前位置，避免切标签页时地图跳动 |

## 待实现功能

- [x] 多边形绘制工具
- [x] 多边形管理（删除、重命名、改色）
- [x] 导入/导出数据
- [x] 数据统计与元素列表缩放
- [ ] 地图量测（距离/面积）
- [ ] 离线地图支持
- [ ] 符号渲染（不同类型地质点使用不同符号）
- [ ] 地质界线绘制（断层、地层界线）
- [ ] 坐标转换（WGS84 ↔ CGCS2000）

## 许可证

MIT License

## 联系方式

如有问题或建议，请提交 Issue 或联系开发团队。

---

## 开发日志

### 2026-07-26：桌面端制图增强 + 多边形管理 + 导入导出测试

**多边形属性编辑页（PolygonEditPage）**
- 新增 `PolygonEditPage`：绘制多边形完成后进入属性编辑页
- 支持自定义多边形名称（不再自动生成）
- 16 色预设调色板 + 十六进制颜色输入，实时预览填充色
- 岩性和地层独立输入框
- 通过 `PolygonEditCompletedMessage` 消息与 MapViewModel 解耦通信

**多边形管理页（PolygonManagePage）**
- 新增 Tab "管理"：列表展示所有多边形
- 每项显示：颜色色块 | 名称 | 岩性 | 顶点数 | 创建时间
- 操作按钮：🔍 缩放到地图 | ✏️ 重命名 | 🎨 改颜色 | 🗑️ 删除
- 删除/重命名/改色后自动同步到地图和其他页面
- 内置导入/导出快捷按钮

**统计页增强**
- 新增详细元素列表（地质点/路线/多边形），每个元素可点击 🔍 缩放到地图位置
- 类型筛选器：全部 / 地质点 / 路线 / 多边形
- 点击缩放时自动切换到地图 Tab

**DataService 扩展**
- 新增 `UpdatePolygonAsync`、`DeletePolygonAsync`、`RenamePolygonAsync` 方法
- `ClearAllDataAsync` 改用 `DeletePolygonAsync` 方法

**消息机制扩展**
- 新增 `PolygonEditCompletedMessage`：多边形编辑完成通知
- `NavigateToPointMessage.NavigateTarget` 新增 `SwitchTab` 属性：控制是否自动切换到地图 Tab

**导入/导出测试指南**
- README 中新增完整测试文档：桌面端往返测试、跨平台测试、边界情况测试、数据完整性验证

### 2026-07-04：Android 打包修复 + 地图点击交互 + 制图功能

**Android 打包修复**

- **AndroidManifest.xml**：添加 `android:extractNativeLibs="true"`（确保 ArcGIS 原生 .so 库正确解压）和 `android:usesCleartextTraffic="true"`（允许 API Key 认证通信）
- **csproj 修复**：将 `AndroidEnableMultiDex=true` 和 `JavaMaximumHeapSize=2G` 提升到主 PropertyGroup，Debug/Release 均生效；`AndroidDexTool=d8` + `AndroidR8LinkBehavior=None` 仅在 Release 启用，避免 Debug 触发 r8 崩溃
- **签名修复**：keystore 密码和 alias 错误导致 APK 未签名，重建 keystore（alias=`zz`, storepass/keypass=`051014`）；旧 keystore 备份为 `debug.keystore.bak`
- 打包命令：`dotnet publish -f net10.0-android -c Release -o publish`

**地图点击交互（MapPage）**

- **MapPage.xaml**：MapView 添加 `GeoViewTapped="OnMapTapped"` 事件
- **MapPage.xaml.cs**：点击事件转发给 ViewModel 的 `HandleMapTappedAsync`
- **MapViewModel.HandleMapTappedAsync**：点击地图任意位置 → 投影到 WGS84 → 弹出输入框 → 输入名称 → 直接在点击位置创建观察点地质点
- 解决了移动端"操作不了地质点"的问题，无需切换到采集页面

**桌面端制图功能（StatisticsPage）**

- 新增 `Views/StatisticsPage.xaml` + `StatisticsPage.xaml.cs`
- 新增 `ViewModels/StatisticsViewModel.cs`
- AppShell 新增"统计"标签页，展示数据类型分布、点类型统计、数据摘要
- 支持一键导出数据

**导入导出功能测试**

- 新增 `Tests/GeologyMappingLite.Tests/` 测试项目（xUnit）
- `DataServiceTests`：覆盖 JSON 序列化/反序列化、导入导出往返测试、原子写入验证

### 2026-07-03：Android 端地质点/坐标/删除修复

**Android 端地质点不显示**
- **GraphicsOverlay 重复叠加**：`MapViewModel.InitializeAsync()` 每次 `OnAppearing` 都创建新的 overlay 并添加到 MapView，导致 Android 上渲染异常。添加 `_overlaysInitialized` 标志仅首次创建。
- **脆弱的服务定位模式**：`CollectionViewModel` 使用 `App.Current?.Handler?.MauiContext?.Services?.GetService<LocationService>()` 获取定位服务，Android 上 Handler 可能为 null。改为构造函数注入。
- **坐标 (0,0) 验证**：GPS 失败时阻止创建无效地质点，提示用户手动输入或先定位。

**采集点坐标不显示**
- `CollectionPage.xaml` 点列表只显示 Name 和 PointType，没有经纬度。修改 ItemTemplate 增加 lat/lon 显示。

**删除后地图残留（桌面端）**
- `DataService.SaveToFileAsync` 改为原子写入（写临时文件→删除原文件→重命名），异常不再静默吞掉。
- `LoadPointsAsync/RoutesAsync/PolygonsAsync` 末尾增加 overlay 可见性切换以强制地图重渲染。

**APK 打包问题**
- Release 配置下 `java.exe` 退出代码 2，是 r8/DEX 处理 ArcGIS 原生库的已知问题。
- 解决方案：使用 `AndroidR8LinkBehavior=None` 跳过 r8 优化，配合 `AndroidEnableMultiDex=true` 和 `AndroidDexTool=d8`。
- csproj 已添加 `AndroidEnableMultiDex=true`、`JavaMaximumHeapSize=2G`。
