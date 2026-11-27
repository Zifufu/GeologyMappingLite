using GeologyMappingLite.ViewModels;

namespace GeologyMappingLite.Views;

public partial class MapPage : ContentPage
{
    private readonly MapViewModel _viewModel;

    public MapPage(MapViewModel viewModel)
    {
        InitializeComponent();
        _viewModel = viewModel;
        BindingContext = _viewModel;
    }

    protected override async void OnAppearing()
    {
        base.OnAppearing();
        _viewModel.SetMapView(mapView);
        await _viewModel.InitializeAsync();
    }

    private void OnBasemapChanged(object sender, EventArgs e)
    {
        if (sender is Picker picker)
        {
            _viewModel.ChangeBasemapCommand.Execute(picker.SelectedIndex);
        }
    }

    private async void OnMapTapped(object sender, Esri.ArcGISRuntime.Maui.GeoViewInputEventArgs e)
    {
        await _viewModel.HandleMapTappedAsync(e);
    }
}
