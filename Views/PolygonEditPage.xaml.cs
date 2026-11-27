using GeologyMappingLite.ViewModels;

namespace GeologyMappingLite.Views;

[QueryProperty(nameof(VertexCount), "vertexCount")]
[QueryProperty(nameof(DefaultLithology), "lithology")]
public partial class PolygonEditPage : ContentPage
{
    private readonly PolygonEditViewModel _viewModel;

    // Query properties — Shell 导航传入的参数
    public string VertexCount { get; set; } = "0";
    public string DefaultLithology { get; set; } = string.Empty;

    public PolygonEditPage(PolygonEditViewModel viewModel)
    {
        InitializeComponent();
        _viewModel = viewModel;
        BindingContext = _viewModel;
    }

    protected override void OnAppearing()
    {
        base.OnAppearing();

        var count = int.TryParse(VertexCount, out var c) ? c : 0;
        var lithology = Uri.UnescapeDataString(DefaultLithology ?? string.Empty);
        _viewModel.Initialize(count, lithology);
    }
}
