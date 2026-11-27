using Esri.ArcGISRuntime;
using Esri.ArcGISRuntime.Maui;
using GeologyMappingLite.Services;
using GeologyMappingLite.ViewModels;
using GeologyMappingLite.Views;
using Microsoft.Extensions.Logging;

namespace GeologyMappingLite;

public static class MauiProgram
{
    public static MauiApp CreateMauiApp()
    {
        var builder = MauiApp.CreateBuilder();
        builder
            .UseMauiApp<App>()
            .UseArcGISRuntime(config =>
            {
                config.UseApiKey("AAPTahvJHgVmseTnnotiEJ1qa1A..oHsyJK_NLUjC-zpIKWy9DTY5K0j9Jz1xUtCxe5qnGZw8kc9AHz8LiVHx6aR_GnfesDG4D4Ugkyt6-O9qqCyX0_79wqZgaTVjoLC-JYMVeuDnSU3wXgdnlahx9gZJ9dPMy3Dzm39pIK8UENxNWrIHcxqmnxpFc8MOChqodH0URucbS6Oky-BWoky_e-PCSeB7xdg1N9eTzHIZk-_Is7ppEDRybT2tq9OxINQCQv1WGNqEVa6_fntF1Q..AT1_bP230izX");
            })
            .ConfigureFonts(fonts =>
            {
                fonts.AddFont("OpenSans-Regular.ttf", "OpenSansRegular");
                fonts.AddFont("OpenSans-Semibold.ttf", "OpenSansSemibold");
            });

        builder.Services.AddSingleton<ArcGISService>();
        builder.Services.AddSingleton<DataService>();
        builder.Services.AddSingleton<LocationService>();
        builder.Services.AddSingleton<SharedLocationService>();
        builder.Services.AddSingleton<LithologyColorService>();
        builder.Services.AddTransient<MapViewModel>();
        builder.Services.AddTransient<CollectionViewModel>();
        builder.Services.AddTransient<StatisticsViewModel>();
        builder.Services.AddTransient<LegendViewModel>();
        builder.Services.AddTransient<PolygonEditViewModel>();
        builder.Services.AddTransient<PolygonManageViewModel>();
        builder.Services.AddTransient<PolygonEditPage>();
        builder.Services.AddTransient<PolygonManagePage>();

#if DEBUG
        builder.Logging.AddDebug();
#endif

        return builder.Build();
    }
}
