using GeologyMappingLite.Views;

namespace GeologyMappingLite;

public partial class AppShell : Shell
{
    public AppShell()
    {
        InitializeComponent();

        // 注册非 Tab 页面路由
        Routing.RegisterRoute("PolygonEditPage", typeof(PolygonEditPage));
    }
}
