using GeologyMappingLite.ViewModels;

namespace GeologyMappingLite.Views;

public partial class LegendPage : ContentPage
{
    private readonly LegendViewModel _viewModel;

    public LegendPage(LegendViewModel viewModel)
    {
        InitializeComponent();
        _viewModel = viewModel;
        BindingContext = _viewModel;
    }

    protected override async void OnAppearing()
    {
        base.OnAppearing();
        await _viewModel.LoadLegendAsync();
    }
}
