using GeologyMappingLite.Models;
using GeologyMappingLite.ViewModels;

namespace GeologyMappingLite.Views;

public partial class CollectionPage : ContentPage
{
    private readonly CollectionViewModel _viewModel;

    public CollectionPage(CollectionViewModel viewModel)
    {
        InitializeComponent();
        _viewModel = viewModel;
        BindingContext = _viewModel;
    }

    protected override async void OnAppearing()
    {
        base.OnAppearing();
        await _viewModel.LoadDataAsync();
    }

    private void OnPointTapped(object sender, ItemTappedEventArgs e)
    {
        if (e.Item is GeoPoint point)
        {
            _viewModel.SelectPoint(point);
        }
    }

    private async void OnDeletePointClicked(object sender, EventArgs e)
    {
        if (sender is Button button && button.CommandParameter is GeoPoint point)
        {
            await _viewModel.DeletePointAsync(point);
        }
    }

    private async void OnDeleteRouteClicked(object sender, EventArgs e)
    {
        if (sender is Button button && button.CommandParameter is GeoRoute route)
        {
            await _viewModel.DeleteRouteAsync(route);
        }
    }
}