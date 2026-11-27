﻿using GeologyMappingLite.Services;

namespace GeologyMappingLite;

public partial class App : Application
{
    public App()
    {
        InitializeComponent();
    }

    protected override Window CreateWindow(IActivationState? activationState)
    {
        return new Window(new AppShell());
    }

    public static ArcGISService ArcGISService => Current!.Handler!.MauiContext!.Services.GetRequiredService<ArcGISService>();
    public static DataService DataService => Current!.Handler!.MauiContext!.Services.GetRequiredService<DataService>();
    public static LocationService LocationService => Current!.Handler!.MauiContext!.Services.GetRequiredService<LocationService>();
}