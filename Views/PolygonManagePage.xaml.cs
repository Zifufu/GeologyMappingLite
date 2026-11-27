using GeologyMappingLite.ViewModels;

namespace GeologyMappingLite.Views;

public partial class PolygonManagePage : ContentPage
{
    private readonly PolygonManageViewModel _viewModel;

    public PolygonManagePage(PolygonManageViewModel viewModel)
    {
        InitializeComponent();
        _viewModel = viewModel;
        BindingContext = _viewModel;
    }

    protected override async void OnAppearing()
    {
        base.OnAppearing();
        await _viewModel.LoadPolygonsAsync();
    }
}
